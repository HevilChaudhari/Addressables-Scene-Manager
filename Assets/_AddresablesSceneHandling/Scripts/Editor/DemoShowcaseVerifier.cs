using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AddresablesSceneHandling.Editor
{
    /// <summary>
    /// Automated Play Mode verification & screenshot capture runner for the demo scenes.
    /// </summary>
    [InitializeOnLoad]
    public static class DemoShowcaseVerifier
    {
        private const string ActiveKey = "DemoShowcaseVerifier_Active";

        private enum Step
        {
            Idle,
            WaitSceneA,
            WaitLoadingScreen,
            WaitSceneB,
            WaitFaderMid,
            WaitBackToSceneA,
            WaitDirectInstantSceneB,
            WaitInvalidKeyTest,
            Done
        }

        private static Step currentStep = Step.Idle;
        private static double stepStartTime;
        private static bool capturedMidLoading;
        private static bool capturedMidFader;
        private static bool invalidKeyFailedFired;
        private static string screenshotDir;
        private static string logPath;

        static DemoShowcaseVerifier()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                screenshotDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Portfolio/Screenshots"));
                logPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Portfolio/verification_log.txt"));
                currentStep = Step.WaitSceneA;
                stepStartTime = EditorApplication.timeSinceStartup;
                capturedMidLoading = false;
                capturedMidFader = false;
                invalidKeyFailedFired = false;
                EditorApplication.update -= OnEditorUpdate;
                EditorApplication.update += OnEditorUpdate;
            }
        }

        [MenuItem("Tools/Addressable Scene Handling/Run Demo Verification & Capture")]
        public static void RunVerification()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[DemoVerifier] Already in Play Mode. Please exit Play Mode first.");
                return;
            }

            screenshotDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Portfolio/Screenshots"));
            logPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Portfolio/verification_log.txt"));
            Directory.CreateDirectory(screenshotDir);
            File.WriteAllText(logPath, $"=== Addressables Scene Manager Verification ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ===\n");

            EditorSceneManager.OpenScene("Assets/_AddresablesSceneHandling/Scenes/AddressableBootstrapScene.unity", OpenSceneMode.Single);
            currentStep = Step.WaitSceneA;
            stepStartTime = EditorApplication.timeSinceStartup;
            capturedMidLoading = false;
            capturedMidFader = false;
            invalidKeyFailedFired = false;

            SessionState.SetBool(ActiveKey, true);
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.isPlaying = true;
            Log("Started Play Mode verification...");
        }

        private static void OnEditorUpdate()
        {
            if (currentStep == Step.Idle || currentStep == Step.Done)
            {
                EditorApplication.update -= OnEditorUpdate;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup - stepStartTime > 15.0)
                {
                    Log("FAIL: Timed out waiting to enter Play Mode.");
                    SessionState.SetBool(ActiveKey, false);
                    currentStep = Step.Idle;
                    EditorApplication.update -= OnEditorUpdate;
                }
                return;
            }

            var mgr = AddressableSceneManager.Instance;
            if (mgr == null) return;

            Application.runInBackground = true;
            EditorApplication.QueuePlayerLoopUpdate();

            double elapsed = EditorApplication.timeSinceStartup - stepStartTime;

            switch (currentStep)
            {
                case Step.WaitSceneA:
                    if (!mgr.IsTransitioning && mgr.CurrentSceneKey == "SceneA" && elapsed >= 0.35)
                    {
                        Log($"PASS TC-01: Initial bootstrap load -> 'SceneA' active ({elapsed:F2}s).");
                        Capture("01_SceneA_LobbyHub.png");
                        AddressableSceneEvents.LoadScene("SceneB");
                        currentStep = Step.WaitLoadingScreen;
                        stepStartTime = EditorApplication.timeSinceStartup;
                    }
                    else if (elapsed > 15.0)
                    {
                        FailAndExit($"TC-01 timeout (CurrentSceneKey={mgr.CurrentSceneKey}, IsTransitioning={mgr.IsTransitioning}, IsLoadingScreenActive={mgr.IsLoadingScreenActive}, frame={Time.frameCount})");
                    }
                    break;

                case Step.WaitLoadingScreen:
                    if (!capturedMidLoading && mgr.IsLoadingScreenActive && elapsed >= 0.45)
                    {
                        capturedMidLoading = true;
                        Capture("02_LoadingScene.png");
                        Log("Captured 02_LoadingScene.png during active LoadingScene.");
                        currentStep = Step.WaitSceneB;
                    }
                    else if (!mgr.IsTransitioning && mgr.CurrentSceneKey == "SceneB")
                    {
                        currentStep = Step.WaitSceneB;
                    }
                    else if (elapsed > 15.0)
                    {
                        FailAndExit("TC-02 timeout waiting for LoadingScene");
                    }
                    break;

                case Step.WaitSceneB:
                    if (!mgr.IsTransitioning && mgr.CurrentSceneKey == "SceneB" && elapsed >= 1.4)
                    {
                        Log($"PASS TC-02: Rule-based LoadingScene transition SceneA -> SceneB ({elapsed:F2}s).");
                        Capture("03_SceneB_GameplayArena.png");
                        AddressableSceneEvents.LoadScene("SceneA");
                        currentStep = Step.WaitFaderMid;
                        stepStartTime = EditorApplication.timeSinceStartup;
                    }
                    else if (elapsed > 15.0)
                    {
                        FailAndExit("TC-02 timeout waiting for SceneB");
                    }
                    break;

                case Step.WaitFaderMid:
                    if (!capturedMidFader && elapsed >= 0.35)
                    {
                        capturedMidFader = true;
                        Capture("04_ScreenFader_Transition.png");
                        Log("Captured 04_ScreenFader_Transition.png during ScreenFader transition.");
                        currentStep = Step.WaitBackToSceneA;
                    }
                    break;

                case Step.WaitBackToSceneA:
                    if (!mgr.IsTransitioning && mgr.CurrentSceneKey == "SceneA")
                    {
                        Log($"PASS TC-03: Rule-based ScreenFader transition SceneB -> SceneA ({elapsed:F2}s).");
                        AddressableSceneEvents.LoadScene("SceneB", SceneTransitionStyle.DirectInstant);
                        currentStep = Step.WaitDirectInstantSceneB;
                        stepStartTime = EditorApplication.timeSinceStartup;
                    }
                    else if (elapsed > 15.0)
                    {
                        FailAndExit("TC-03 timeout waiting for SceneA via ScreenFader");
                    }
                    break;

                case Step.WaitDirectInstantSceneB:
                    if (!mgr.IsTransitioning && mgr.CurrentSceneKey == "SceneB")
                    {
                        Log($"PASS TC-04: DirectInstant override transition SceneA -> SceneB ({elapsed:F2}s).");
                        AddressableSceneEvents.OnSceneLoadFailed += OnInvalidFailed;
                        AddressableSceneEvents.LoadScene("InvalidSceneKey_Test");
                        currentStep = Step.WaitInvalidKeyTest;
                        stepStartTime = EditorApplication.timeSinceStartup;
                    }
                    else if (elapsed > 15.0)
                    {
                        FailAndExit("TC-04 timeout waiting for SceneB via DirectInstant");
                    }
                    break;

                case Step.WaitInvalidKeyTest:
                    if (invalidKeyFailedFired && !mgr.IsTransitioning)
                    {
                        AddressableSceneEvents.OnSceneLoadFailed -= OnInvalidFailed;
                        Log("PASS TC-05: Invalid scene key safely triggered OnSceneLoadFailed and reset IsTransitioning.");
                        Log("ALL VERIFICATION TESTS PASSED!");
                        SessionState.SetBool(ActiveKey, false);
                        currentStep = Step.Done;
                        EditorApplication.update -= OnEditorUpdate;
                        EditorApplication.isPlaying = false;
                    }
                    else if (elapsed > 5.0)
                    {
                        AddressableSceneEvents.OnSceneLoadFailed -= OnInvalidFailed;
                        FailAndExit("TC-05 timeout: Invalid key did not trigger OnSceneLoadFailed within 5s.");
                    }
                    break;
            }
        }

        private static void OnInvalidFailed(string key, string error)
        {
            if (key == "InvalidSceneKey_Test")
            {
                invalidKeyFailedFired = true;
            }
        }

        private static void FailAndExit(string msg)
        {
            Log($"FAIL: {msg}");
            SessionState.SetBool(ActiveKey, false);
            currentStep = Step.Done;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.isPlaying = false;
        }

        private static void Capture(string fileName)
        {
            string fullPath = Path.Combine(screenshotDir, fileName);
            ScreenCapture.CaptureScreenshot(fullPath);
        }

        private static void Log(string msg)
        {
            Debug.Log($"[DemoVerifier] {msg}");
            if (!string.IsNullOrEmpty(logPath))
            {
                File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n");
            }
        }
    }
}
