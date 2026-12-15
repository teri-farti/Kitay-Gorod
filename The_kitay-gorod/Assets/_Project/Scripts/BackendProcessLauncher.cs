using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

public sealed class BackendProcessLauncher : MonoBehaviour
{
    private static BackendProcessLauncher instance;
    private Process backendProcess;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (instance != null) return;
        var owner = new GameObject("Backend Process Launcher");
        DontDestroyOnLoad(owner);
        instance = owner.AddComponent<BackendProcessLauncher>();
#endif
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        StartBackend();
    }

    private void StartBackend()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        string executable = Path.Combine(Application.streamingAssetsPath, "KitayGorodBackend.exe");
        if (!File.Exists(executable))
        {
            UnityEngine.Debug.LogError("Python backend was not bundled: " + executable);
            return;
        }

        try
        {
            backendProcess = Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable),
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogError("Could not start Python backend: " + exception.Message);
        }
#endif
    }

    private void OnApplicationQuit()
    {
        if (backendProcess == null) return;

        try
        {
            if (!backendProcess.HasExited)
            {
                backendProcess.Kill();
                backendProcess.WaitForExit(3000);
            }
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogWarning("Could not stop Python backend cleanly: " + exception.Message);
        }
        finally
        {
            backendProcess.Dispose();
            backendProcess = null;
        }
    }
}
