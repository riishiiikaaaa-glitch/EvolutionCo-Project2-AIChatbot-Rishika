using System.Diagnostics;   // For Process
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class MacTextToSpeech
{
    public static void Speak(string text)
    {
        // Only run on macOS
        if (Application.platform != RuntimePlatform.OSXEditor &&
            Application.platform != RuntimePlatform.OSXPlayer)
        {
            Debug.LogWarning("MacTextToSpeech only works on macOS.");
            return;
        }

        if (string.IsNullOrEmpty(text))
            return;

        // Escape quotes so the shell doesn't break
        string escaped = text.Replace("\"", "\\\"");

        var psi = new ProcessStartInfo
        {
            FileName = "/usr/bin/say",
            Arguments = $"\"{escaped}\"",
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            Process.Start(psi);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to run macOS 'say' command: " + e.Message);
        }
    }
}
