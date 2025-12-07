using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class ContinuousMicListener : MonoBehaviour
{
    [Header("Recording")]
    public int sampleRate = 16000;
    public int chunkSeconds = 3;

    [Header("Speech Detection")]
    [Range(0f, 0.2f)]
    public float voiceThreshold = 0.02f;   // how loud it must be to count as speech
    public float minSecondsBetweenQueries = 3f;  // avoid spamming Whisper

    [Header("References")]
    public OllamaChat ollamaChat;   // drag your OllamaManager here in Inspector

    public string micDevice;
    public AudioClip micClip;
    public int nextSampleToProcess;
    public int chunkSize;
    public float lastSentTime;

    // Paths for Whisper
    public const string WhisperPath = "/opt/homebrew/bin/whisper-cli";
    public string modelPath;
    public string tempWavPath;
    public string tempTxtBasePath;   // whisper adds .txt

    public void Start()
    {
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("ContinuousMicListener: No microphone detected.");
            enabled = false;
            return;
        }

        micDevice = Microphone.devices[0];
        chunkSize = sampleRate * chunkSeconds;

        // 30-second circular buffer
        micClip = Microphone.Start(micDevice, true, 30, sampleRate);
        nextSampleToProcess = 0;

        // Build paths
        string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal);
        modelPath = Path.Combine(home, "ggml-base.en.bin");
        tempWavPath = Path.Combine(Application.temporaryCachePath, "unity_stt_chunk.wav");
        tempTxtBasePath = Path.Combine(Application.temporaryCachePath, "unity_stt_chunk");

        Debug.Log($"ContinuousMicListener: Listening on mic: {micDevice}");
        Debug.Log($"ContinuousMicListener: Model path: {modelPath}");
        Debug.Log($"ContinuousMicListener: Temp wav: {tempWavPath}");
    }

    public void Update()
    {
        if (micClip == null) return;

        int currentPosition = Microphone.GetPosition(micDevice);
        if (currentPosition < 0) return;

        int samplesAvailable = currentPosition - nextSampleToProcess;
        if (samplesAvailable < 0)
            samplesAvailable += micClip.samples;

        // Process as many whole chunks as we have
        while (samplesAvailable >= chunkSize)
        {
            float[] samples = new float[chunkSize];
            micClip.GetData(samples, nextSampleToProcess);

            float level = ComputeAverageLevel(samples);

            // Only react if this chunk is "loud enough" AND we haven't just sent one
            if (level >= voiceThreshold && Time.time - lastSentTime >= minSecondsBetweenQueries)
            {
                lastSentTime = Time.time;
                Debug.Log($"ContinuousMicListener: Speech detected (avg level {level:F4}). Sending to Whisper...");
                HandleSpeechChunk(samples);
            }

            nextSampleToProcess = (nextSampleToProcess + chunkSize) % micClip.samples;
            samplesAvailable -= chunkSize;
        }
    }

    public float ComputeAverageLevel(float[] samples)
    {
        float sum = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            sum += Mathf.Abs(samples[i]);
        }
        return sum / samples.Length;
    }

    public void HandleSpeechChunk(float[] samples)
    {
        // Turn raw samples into an AudioClip so we can re-use our WAV helper
        AudioClip clip = AudioClip.Create("speechChunk", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);

        // Save to WAV
        MicToWav.Save(clip, tempWavPath);

        // Run Whisper on the WAV file
        string transcript = RunWhisper(tempWavPath);

        if (!string.IsNullOrEmpty(transcript))
        {
            Debug.Log("Whisper heard: " + transcript);

            if (ollamaChat != null)
            {
                ollamaChat.AskOllama(transcript);
            }
        }
        else
        {
            Debug.Log("ContinuousMicListener: Whisper produced empty transcript (maybe noise).");
        }
    }

    public string RunWhisper(string wavPath)
    {
        if (!File.Exists(WhisperPath))
        {
            Debug.LogError("Whisper CLI not found at: " + WhisperPath);
            return null;
        }

        if (!File.Exists(modelPath))
        {
            Debug.LogError("Whisper model not found at: " + modelPath);
            return null;
        }

        // Whisper will create tempTxtBasePath + ".txt"
        string outBase = tempTxtBasePath;
        string outTxt = outBase + ".txt";

        // Delete old result if any
        if (File.Exists(outTxt))
            File.Delete(outTxt);

        var psi = new ProcessStartInfo
        {
            FileName = WhisperPath,
            Arguments = $"-m \"{modelPath}\" -f \"{wavPath}\" -otxt -of \"{outBase}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = false,
            RedirectStandardError = false
        };

        try
        {
            var proc = Process.Start(psi);
            proc.WaitForExit();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error running whisper-cli: " + e.Message);
            return null;
        }

        if (!File.Exists(outTxt))
        {
            Debug.LogError("Whisper output file not found: " + outTxt);
            return null;
        }

        string text = File.ReadAllText(outTxt).Trim();
        return text;
    }
}
