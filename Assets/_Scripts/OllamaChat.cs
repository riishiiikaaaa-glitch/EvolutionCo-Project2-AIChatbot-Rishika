using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class OllamaRequest
{
    public string model;
    public string prompt;
    public bool stream;
}

[System.Serializable]
public class OllamaResponse
{
    public string model;
    public string response;
    public bool done;
}

public class OllamaChat : MonoBehaviour
{
    public const string Url = "http://localhost:11434/api/generate";
    public const string ModelName = "llama3.2:3b";

    [SerializeField] public Animator characterAnimator;
    [SerializeField] public string talkingParam = "IsTalking";

    // Simple test: send a message when the scene starts
    public void Start()
    {
        AskOllama("You are a friendly AI character inside Unity. When the user speaks or types, respond casually like a real conversation. Always answer as the character in the scene. Start by greeting the user.");
    }

    // Called every frame
public void Update()
{
    // When you press H on the keyboard, send "Hello" to the AI
    if (Input.GetKeyDown(KeyCode.H))
    {
        AskOllama("Hello! I am saying hi to you. Please answer me like a friendly chatbot.");
    }
}

    // You can call this from buttons / other scripts
    public void AskOllama(string userMessage)
    {
        StartCoroutine(SendToOllamaCoroutine(userMessage));
    }

    public IEnumerator SendToOllamaCoroutine(string userMessage)
    {
        // Start talking anim
        if (characterAnimator != null && !string.IsNullOrEmpty(talkingParam))
        {
            characterAnimator.SetBool(talkingParam, true);
        }

        // Build request body
        OllamaRequest req = new OllamaRequest
        {
            model = ModelName,
            prompt = userMessage,
            stream = false   // single JSON response (not streaming)
        };

        string jsonBody = JsonUtility.ToJson(req);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        // Create POST request
        using (UnityWebRequest request = new UnityWebRequest(Url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // Send and wait
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Ollama error: " + request.error);
            }
            else
            {
                string json = request.downloadHandler.text;
                Debug.Log("Raw JSON from Ollama: " + json);

                // Try to parse just the 'response' field
                OllamaResponse resp = JsonUtility.FromJson<OllamaResponse>(json);
                if (resp != null)
                {
                    Debug.Log("Ollama says: " + resp.response);

                    // 🔊 NEW: speak the response using macOS voice
                    MacTextToSpeech.Speak(resp.response);
                }
            }
        }

        // Stop talking anim
        if (characterAnimator != null && !string.IsNullOrEmpty(talkingParam))
        {
            characterAnimator.SetBool(talkingParam, false);
        }
    }
}
