using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace AddresablesSceneHandling.Demo
{
    /// <summary>
    /// Demo helper that animates a 3D centerpiece and displays live AddressableSceneEvents
    /// in the demo scene HUD for visual verification and portfolio showcase.
    /// </summary>
    public class DemoSceneHUD : MonoBehaviour
    {
        [Header("3D Centerpiece")]
        [SerializeField] private Transform centerpiece;
        [SerializeField] private Vector3 rotationSpeed = new Vector3(12f, 28f, 8f);
        [SerializeField] private float floatAmplitude = 0.15f;
        [SerializeField] private float floatFrequency = 1.2f;

        [Header("Live Event Feed (Optional)")]
        [SerializeField] private TextMeshProUGUI eventLogText;
        [SerializeField] private TextMeshProUGUI activeSceneBadgeText;
        [SerializeField] private int maxLogLines = 5;

        private Vector3 startPosition;
        private static readonly List<string> sharedLogHistory = new List<string>();

        private void Start()
        {
            if (centerpiece != null)
            {
                startPosition = centerpiece.localPosition;
            }

            RefreshTexts();
        }

        private void OnEnable()
        {
            AddressableSceneEvents.OnSceneLoadStarted += HandleLoadStarted;
            AddressableSceneEvents.OnSceneLoaded += HandleLoaded;
            AddressableSceneEvents.OnSceneUnloaded += HandleUnloaded;
            AddressableSceneEvents.OnSceneLoadFailed += HandleFailed;
        }

        private void OnDisable()
        {
            AddressableSceneEvents.OnSceneLoadStarted -= HandleLoadStarted;
            AddressableSceneEvents.OnSceneLoaded -= HandleLoaded;
            AddressableSceneEvents.OnSceneUnloaded -= HandleUnloaded;
            AddressableSceneEvents.OnSceneLoadFailed -= HandleFailed;
        }

        private void Update()
        {
            if (centerpiece != null)
            {
                centerpiece.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
                float yOffset = Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
                centerpiece.localPosition = startPosition + new Vector3(0f, yOffset, 0f);
            }
        }

        private void HandleLoadStarted(string key) => AppendLog($"<color=#60A5FA>[Start]</color> Loading '{key}'...");
        private void HandleLoaded(string key, SceneInstance instance) => AppendLog($"<color=#34D399>[Loaded]</color> '{key}' ({instance.Scene.name})");
        private void HandleUnloaded(string key) => AppendLog($"<color=#FBBF24>[Unloaded]</color> '{key}' released");
        private void HandleFailed(string key, string error) => AppendLog($"<color=#F87171>[Failed]</color> '{key}': {error}");

        private void AppendLog(string entry)
        {
            sharedLogHistory.Add(entry);
            while (sharedLogHistory.Count > maxLogLines)
            {
                sharedLogHistory.RemoveAt(0);
            }
            RefreshTexts();
        }

        private void RefreshTexts()
        {
            if (activeSceneBadgeText != null && AddressableSceneManager.Instance != null)
            {
                string activeKey = string.IsNullOrEmpty(AddressableSceneManager.Instance.CurrentSceneKey)
                    ? "Initializing"
                    : AddressableSceneManager.Instance.CurrentSceneKey;
                activeSceneBadgeText.text = $"ACTIVE KEY: {activeKey}";
            }

            if (eventLogText != null)
            {
                eventLogText.text = sharedLogHistory.Count > 0
                    ? string.Join("\n", sharedLogHistory)
                    : "<color=#94A3B8>Waiting for scene events...</color>";
            }
        }
    }
}
