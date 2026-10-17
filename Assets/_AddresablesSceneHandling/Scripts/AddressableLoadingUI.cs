using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Lightweight UI component that can sit inside the Loading Scene to show progress and spinners.
    /// </summary>
    public class AddressableLoadingUI : MonoBehaviour
    {
        [Header("UI References (Optional)")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Transform spinnerIcon;
        [SerializeField] private float spinnerSpeed = 180f;

        private void OnEnable()
        {
            AddressableSceneEvents.OnSceneLoadStarted += HandleLoadStarted;
            AddressableSceneEvents.OnSceneLoadProgress += HandleProgress;
            AddressableSceneEvents.OnSceneLoaded += HandleLoaded;
            AddressableSceneEvents.OnSceneLoadFailed += HandleLoadFailed;

            if (progressBar != null) progressBar.value = 0f;
            if (statusText != null) statusText.text = "Loading scene...";
        }

        private void OnDisable()
        {
            AddressableSceneEvents.OnSceneLoadStarted -= HandleLoadStarted;
            AddressableSceneEvents.OnSceneLoadProgress -= HandleProgress;
            AddressableSceneEvents.OnSceneLoaded -= HandleLoaded;
            AddressableSceneEvents.OnSceneLoadFailed -= HandleLoadFailed;
        }

        private void Update()
        {
            if (spinnerIcon != null)
            {
                spinnerIcon.Rotate(0, 0, -spinnerSpeed * Time.unscaledDeltaTime);
            }
        }

        private void HandleLoadStarted(string sceneKey)
        {
            if (statusText != null) statusText.text = $"Loading {sceneKey}...";
            if (progressBar != null) progressBar.value = 0f;
        }

        private void HandleProgress(float progress)
        {
            if (progressBar != null) progressBar.value = progress;
            if (statusText != null) statusText.text = $"Loading... {Mathf.RoundToInt(progress * 100)}%";
        }

        private void HandleLoaded(string sceneKey, UnityEngine.ResourceManagement.ResourceProviders.SceneInstance instance)
        {
            if (statusText != null) statusText.text = "Ready!";
            if (progressBar != null) progressBar.value = 1f;
        }

        private void HandleLoadFailed(string sceneKey, string error)
        {
            if (statusText != null) statusText.text = $"Error loading {sceneKey}: {error}";
        }
    }
}
