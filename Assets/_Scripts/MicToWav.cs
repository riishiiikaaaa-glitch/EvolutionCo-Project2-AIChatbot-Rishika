using System.IO;
using UnityEngine;

public static class MicToWav
{
    public static void Save(AudioClip clip, string path)
    {
        var samples = new float[clip.samples];
        clip.GetData(samples, 0);

        using (var fileStream = CreateEmpty(path))
        {
            WriteAudioClip(fileStream, samples, clip.channels, clip.frequency);
            WriteHeader(fileStream, clip);
        }
    }

    static FileStream CreateEmpty(string filePath)
    {
        var fileStream = new FileStream(filePath, FileMode.Create);
        byte emptyByte = new byte();

        for (int i = 0; i < 44; i++)
            fileStream.WriteByte(emptyByte);

        return fileStream;
    }

    static void WriteAudioClip(FileStream fileStream, float[] samples, int channels, int frequency)
    {
        short bitDepth = 16;
        int bytesPerSample = bitDepth / 8;

        foreach (var sample in samples)
        {
            short intSample = (short)(sample * short.MaxValue);
            var bytes = System.BitConverter.GetBytes(intSample);
            fileStream.Write(bytes, 0, bytes.Length);
        }
    }

    static void WriteHeader(FileStream fileStream, AudioClip clip)
    {
        fileStream.Seek(0, SeekOrigin.Begin);

        var hz = clip.frequency;
        var channels = clip.channels;
        var samples = clip.samples;

        fileStream.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"), 0, 4);
        fileStream.Write(System.BitConverter.GetBytes(fileStream.Length - 8), 0, 4);
        fileStream.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"), 0, 4);
        fileStream.Write(System.Text.Encoding.UTF8.GetBytes("fmt "), 0, 4);
        fileStream.Write(System.BitConverter.GetBytes(16), 0, 4);
        fileStream.Write(System.BitConverter.GetBytes((short)1), 0, 2);
        fileStream.Write(System.BitConverter.GetBytes((short)channels), 0, 2);
        fileStream.Write(System.BitConverter.GetBytes(hz), 0, 4);

        int byteRate = hz * channels * 2;
        fileStream.Write(System.BitConverter.GetBytes(byteRate), 0, 4);

        short blockAlign = (short)(channels * 2);
        fileStream.Write(System.BitConverter.GetBytes(blockAlign), 0, 2);

        short bitsPerSample = 16;
        fileStream.Write(System.BitConverter.GetBytes(bitsPerSample), 0, 2);

        fileStream.Write(System.Text.Encoding.UTF8.GetBytes("data"), 0, 4);
        fileStream.Write(System.BitConverter.GetBytes(samples * channels * 2), 0, 4);
    }
}
