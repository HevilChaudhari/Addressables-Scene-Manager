using System;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Global static event bus to request and monitor Addressable scene transitions from any script.
    /// Supports direct event calls, callback subscription, and Task-based async/await.
    /// </summary>
    public static class AddressableSceneEvents
    {
        /// <summary>
        /// Request loading a scene by its registered key or direct address string.
        /// </summary>
        public static event Action<string> OnLoadSceneRequested;

        /// <summary>
        /// Request loading a scene with optional override to show/hide the loading scene.
        /// </summary>
        public static event Action<string, bool?> OnLoadSceneWithOptionRequested;

        /// <summary>
        /// Request loading a scene with explicit transition style.
        /// </summary>
        public static event Action<string, SceneTransitionStyle> OnLoadSceneWithStyleRequested;

        /// <summary>
        /// Fired when an Addressable scene transition begins.
        /// </summary>
        public static event Action<string> OnSceneLoadStarted;

        /// <summary>
        /// Fired during scene load progress (0.0 to 1.0).
        /// </summary>
        public static event Action<float> OnSceneLoadProgress;

        /// <summary>
        /// Fired when an Addressable scene has completed loading and is activated.
        /// </summary>
        public static event Action<string, SceneInstance> OnSceneLoaded;

        /// <summary>
        /// Fired when an Addressable scene has successfully unloaded.
        /// </summary>
        public static event Action<string> OnSceneUnloaded;

        /// <summary>
        /// Fired if scene loading encountered an error.
        /// </summary>
        public static event Action<string, string> OnSceneLoadFailed;

        /// <summary>
        /// Call this method from any script in your project to request loading a scene by key/address.
        /// Example: AddressableSceneEvents.LoadScene("SceneA");
        /// </summary>
        public static void LoadScene(string sceneKey)
        {
            if (string.IsNullOrEmpty(sceneKey))
            {
                UnityEngine.Debug.LogWarning("[AddressableSceneEvents] LoadScene requested with null or empty key.");
                return;
            }
            OnLoadSceneRequested?.Invoke(sceneKey);
        }

        /// <summary>
        /// Call this method to request loading a scene with explicit control over whether to show the loading screen/scene.
        /// </summary>
        public static void LoadScene(string sceneKey, bool showLoadingScene)
        {
            if (string.IsNullOrEmpty(sceneKey))
            {
                UnityEngine.Debug.LogWarning("[AddressableSceneEvents] LoadScene requested with null or empty key.");
                return;
            }
            OnLoadSceneWithOptionRequested?.Invoke(sceneKey, showLoadingScene);
        }

        /// <summary>
        /// Call this method to request loading a scene with a specific transition style (LoadingScene, ScreenFader, or DirectInstant).
        /// </summary>
        public static void LoadScene(string sceneKey, SceneTransitionStyle transitionStyle)
        {
            if (string.IsNullOrEmpty(sceneKey))
            {
                UnityEngine.Debug.LogWarning("[AddressableSceneEvents] LoadScene requested with null or empty key.");
                return;
            }
            OnLoadSceneWithStyleRequested?.Invoke(sceneKey, transitionStyle);
        }

        /// <summary>
        /// Modern Async/Await API: Awaitable task to load a scene directly from any script.
        /// Example: SceneInstance scene = await AddressableSceneEvents.LoadSceneAsync("SceneA");
        /// </summary>
        public static Task<SceneInstance> LoadSceneAsync(string sceneKey, SceneTransitionStyle? transitionStyle = null)
        {
            if (AddressableSceneManager.Instance == null)
            {
                throw new InvalidOperationException("[AddressableSceneEvents] Cannot load scene async: AddressableSceneManager is not initialized.");
            }
            return AddressableSceneManager.Instance.LoadSceneAsync(sceneKey, transitionStyle);
        }

        // Internal trigger invocations used by AddressableSceneManager
        internal static void TriggerSceneLoadStarted(string sceneKey) => OnSceneLoadStarted?.Invoke(sceneKey);
        internal static void TriggerSceneLoadProgress(float progress) => OnSceneLoadProgress?.Invoke(progress);
        internal static void TriggerSceneLoaded(string sceneKey, SceneInstance instance) => OnSceneLoaded?.Invoke(sceneKey, instance);
        internal static void TriggerSceneUnloaded(string sceneKey) => OnSceneUnloaded?.Invoke(sceneKey);
        internal static void TriggerSceneLoadFailed(string sceneKey, string error) => OnSceneLoadFailed?.Invoke(sceneKey, error);
    }
}
