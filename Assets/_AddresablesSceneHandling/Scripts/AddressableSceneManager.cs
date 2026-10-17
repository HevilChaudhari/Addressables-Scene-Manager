using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Persistent Scene Manager that lives in the Bootstrap scene, orchestrates additive Addressable scene loads/unloads,
    /// manages routing transition rules (From -> To), loading scenes, screen faders, tracks active scene handles,
    /// and supports static events and Task async/await.
    /// </summary>
    [DisallowMultipleComponent]
    public class AddressableSceneManager : MonoBehaviour
    {
        public static AddressableSceneManager Instance { get; private set; }

        [Header("Scene Registry")]
        [Tooltip("Registered scenes with Keys and Addressable References. Configured in custom inspector.")]
        [SerializeField] private List<AddressableSceneEntry> registeredScenes = new List<AddressableSceneEntry>();

        [Header("Transition Routing Rules (From -> To)")]
        [Tooltip("Custom transition rules mapping between specific scenes.")]
        [SerializeField] private List<SceneTransitionRule> transitionRules = new List<SceneTransitionRule>();

        [Header("Startup Configuration")]
        [Tooltip("Key of the initial scene to load automatically after Bootstrap initializes. Leave empty to load manually.")]
        [AddressableSceneKey]
        [SerializeField] private string initialSceneKey = "SceneA";

        [Tooltip("Automatically load the initial scene on Start().")]
        [SerializeField] private bool loadInitialSceneOnStart = true;

        [Header("Default Transition Settings (Fallback)")]
        [Tooltip("Default transition style used when no specific routing rule matches.")]
        [SerializeField] private SceneTransitionStyle defaultTransitionStyle = SceneTransitionStyle.LoadingScene;

        [Tooltip("Default Addressable loading scene/screen.")]
        [SerializeField] private AssetReference loadingSceneReference;

        [Tooltip("Minimum time in seconds to display the loading scene so it doesn't flicker on rapid loads.")]
        [Range(0f, 3f)]
        [SerializeField] private float minimumLoadingTime = 0.5f;

        [Tooltip("Duration of fade-out and fade-in when using ScreenFader style.")]
        [Range(0.1f, 2f)]
        [SerializeField] private float faderDuration = 0.35f;

        [Tooltip("Color of screen fade overlay (usually black).")]
        [SerializeField] private Color faderColor = Color.black;

        [Header("Runtime Status (Read-Only)")]
        [SerializeField] private string currentSceneKey = string.Empty;
        [SerializeField] private bool isTransitioning = false;
        [SerializeField] private bool isLoadingSceneCurrentlyLoaded = false;

        // Current Active Content Scene Trackers
        private AsyncOperationHandle<SceneInstance>? currentSceneHandle;
        private SceneInstance currentSceneInstance;

        // Loading Scene Trackers
        private AsyncOperationHandle<SceneInstance>? loadingSceneHandle;
        private SceneInstance loadingSceneInstance;

        // Fast Lookup Dictionary
        private readonly Dictionary<string, AddressableSceneEntry> registryMap = new Dictionary<string, AddressableSceneEntry>(StringComparer.OrdinalIgnoreCase);

        // Async Task Completion Source for awaitable loads
        private TaskCompletionSource<SceneInstance> currentTaskCompletionSource;

        // Public Accessors
        public string CurrentSceneKey => currentSceneKey;
        public bool IsTransitioning => isTransitioning;
        public bool IsLoadingSceneCurrentlyLoaded => isLoadingSceneCurrentlyLoaded;
        public SceneTransitionStyle DefaultTransitionStyle
        {
            get => defaultTransitionStyle;
            set => defaultTransitionStyle = value;
        }
        public IReadOnlyList<AddressableSceneEntry> RegisteredScenes => registeredScenes;
        public IReadOnlyList<SceneTransitionRule> TransitionRules => transitionRules;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            RebuildRegistry();
        }

        private void OnEnable()
        {
            AddressableSceneEvents.OnLoadSceneRequested += HandleLoadSceneRequested;
            AddressableSceneEvents.OnLoadSceneWithOptionRequested += HandleLoadSceneWithOptionRequested;
            AddressableSceneEvents.OnLoadSceneWithStyleRequested += HandleLoadSceneWithStyleRequested;
        }

        private void OnDisable()
        {
            AddressableSceneEvents.OnLoadSceneRequested -= HandleLoadSceneRequested;
            AddressableSceneEvents.OnLoadSceneWithOptionRequested -= HandleLoadSceneWithOptionRequested;
            AddressableSceneEvents.OnLoadSceneWithStyleRequested -= HandleLoadSceneWithStyleRequested;
        }

        private void Start()
        {
            if (loadInitialSceneOnStart && !string.IsNullOrEmpty(initialSceneKey))
            {
                RequestSceneLoad(initialSceneKey, null);
            }
        }

        public void RebuildRegistry()
        {
            registryMap.Clear();
            foreach (var entry in registeredScenes)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.key))
                {
                    registryMap[entry.key] = entry;
                }
            }
        }

        private void HandleLoadSceneRequested(string key)
        {
            RequestSceneLoad(key, null);
        }

        private void HandleLoadSceneWithOptionRequested(string key, bool? showLoading)
        {
            SceneTransitionStyle? style = null;
            if (showLoading.HasValue)
            {
                style = showLoading.Value ? SceneTransitionStyle.LoadingScene : SceneTransitionStyle.DirectInstant;
            }
            RequestSceneLoad(key, style);
        }

        private void HandleLoadSceneWithStyleRequested(string key, SceneTransitionStyle style)
        {
            RequestSceneLoad(key, style);
        }

        /// <summary>
        /// Request a scene load with an optional specific transition style override.
        /// If override is null, evaluates the Transition Rules matrix (From -> To).
        /// </summary>
        public void RequestSceneLoad(string targetKey, SceneTransitionStyle? styleOverride = null)
        {
            if (isTransitioning)
            {
                Debug.LogWarning($"[AddressableSceneManager] Scene load already in progress. Ignoring request for '{targetKey}'.");
                return;
            }

            if (string.Equals(currentSceneKey, targetKey, StringComparison.OrdinalIgnoreCase) && currentSceneHandle.HasValue)
            {
                Debug.LogWarning($"[AddressableSceneManager] Scene '{targetKey}' is already active.");
                return;
            }

            StartCoroutine(TransitionRoutine(targetKey, styleOverride));
        }

        /// <summary>
        /// Modern Async/Await API: Awaitable method to load scenes asynchronously.
        /// </summary>
        public Task<SceneInstance> LoadSceneAsync(string targetKey, SceneTransitionStyle? styleOverride = null)
        {
            if (isTransitioning)
            {
                Debug.LogWarning($"[AddressableSceneManager] Scene load already in progress. Cannot await load for '{targetKey}'.");
                return Task.FromException<SceneInstance>(new InvalidOperationException($"Scene load in progress. Cannot load '{targetKey}'."));
            }

            if (string.Equals(currentSceneKey, targetKey, StringComparison.OrdinalIgnoreCase) && currentSceneHandle.HasValue)
            {
                return Task.FromResult(currentSceneInstance);
            }

            currentTaskCompletionSource = new TaskCompletionSource<SceneInstance>();
            StartCoroutine(TransitionRoutine(targetKey, styleOverride));
            return currentTaskCompletionSource.Task;
        }

        /// <summary>
        /// Finds the matching transition rule based on CurrentScene -> TargetScene.
        /// Hierarchy: Exact Match -> Destination Wildcard -> Source Wildcard -> Fallback Default.
        /// </summary>
        public SceneTransitionRule ResolveTransitionRule(string fromKey, string toKey)
        {
            if (transitionRules == null || transitionRules.Count == 0) return null;

            SceneTransitionRule targetWildcardMatch = null;
            SceneTransitionRule sourceWildcardMatch = null;

            foreach (var rule in transitionRules)
            {
                if (rule == null) continue;

                bool fromMatches = string.Equals(rule.fromSceneKey, fromKey, StringComparison.OrdinalIgnoreCase);
                bool fromIsWildcard = string.IsNullOrEmpty(rule.fromSceneKey) || rule.fromSceneKey == "<Any>";

                bool toMatches = string.Equals(rule.toSceneKey, toKey, StringComparison.OrdinalIgnoreCase);
                bool toIsWildcard = string.IsNullOrEmpty(rule.toSceneKey) || rule.toSceneKey == "<Any>";

                // 1. Exact Match
                if (fromMatches && toMatches)
                {
                    return rule;
                }

                // 2. Any -> Target
                if (fromIsWildcard && toMatches && targetWildcardMatch == null)
                {
                    targetWildcardMatch = rule;
                }

                // 3. Source -> Any
                if (fromMatches && toIsWildcard && sourceWildcardMatch == null)
                {
                    sourceWildcardMatch = rule;
                }
            }

            return targetWildcardMatch ?? sourceWildcardMatch;
        }

        private IEnumerator TransitionRoutine(string targetKey, SceneTransitionStyle? styleOverride)
        {
            isTransitioning = true;
            AddressableSceneEvents.TriggerSceneLoadStarted(targetKey);

            // Determine addressable target
            object addressableKey = ResolveAddressableTarget(targetKey);
            if (addressableKey == null)
            {
                string err = $"Could not resolve scene key '{targetKey}' in registry or direct Addressables.";
                Debug.LogError($"[AddressableSceneManager] {err}");
                AddressableSceneEvents.TriggerSceneLoadFailed(targetKey, err);
                isTransitioning = false;
                currentTaskCompletionSource?.TrySetException(new KeyNotFoundException(err));
                currentTaskCompletionSource = null;
                yield break;
            }

            // Resolve rule parameters
            SceneTransitionRule matchedRule = ResolveTransitionRule(currentSceneKey, targetKey);

            SceneTransitionStyle activeStyle = styleOverride ?? (matchedRule != null ? matchedRule.transitionStyle : defaultTransitionStyle);
            AssetReference activeLoadingScene = (matchedRule != null && matchedRule.customLoadingScene != null && matchedRule.customLoadingScene.RuntimeKeyIsValid())
                ? matchedRule.customLoadingScene
                : loadingSceneReference;

            float activeMinLoadingTime = (matchedRule != null && matchedRule.customMinimumLoadingTime > 0)
                ? matchedRule.customMinimumLoadingTime
                : minimumLoadingTime;

            float activeFaderDuration = (matchedRule != null && matchedRule.faderDuration > 0)
                ? matchedRule.faderDuration
                : faderDuration;

            Color activeFaderColor = matchedRule != null ? matchedRule.faderColor : faderColor;

            // Step 1: Handle visual intro transition (Loading scene or Screen fader)
            SceneFader fader = null;
            if (activeStyle == SceneTransitionStyle.ScreenFader)
            {
                fader = SceneFader.Instance ?? SceneFader.CreateDefaultFader();
                if (fader != null)
                {
                    fader.SetFadeColor(activeFaderColor);
                    yield return fader.FadeOutRoutine(activeFaderDuration);
                }
            }
            else if (activeStyle == SceneTransitionStyle.LoadingScene)
            {
                bool hasLoadingRef = activeLoadingScene != null && activeLoadingScene.RuntimeKeyIsValid();
                if (hasLoadingRef && !isLoadingSceneCurrentlyLoaded)
                {
                    var loadScreenHandle = Addressables.LoadSceneAsync(activeLoadingScene, LoadSceneMode.Additive, true);
                    while (!loadScreenHandle.IsDone)
                    {
                        yield return null;
                    }

                    if (loadScreenHandle.Status == AsyncOperationStatus.Succeeded)
                    {
                        loadingSceneHandle = loadScreenHandle;
                        loadingSceneInstance = loadScreenHandle.Result;
                        isLoadingSceneCurrentlyLoaded = true;
                        SceneManager.SetActiveScene(loadingSceneInstance.Scene);
                    }
                    else
                    {
                        Debug.LogWarning("[AddressableSceneManager] Loading scene failed to load additively. Proceeding without it.");
                    }
                }
            }

            float transitionStartTime = Time.realtimeSinceStartup;

            // Step 2: Unload currently active content scene
            if (currentSceneHandle.HasValue && currentSceneHandle.Value.IsValid())
            {
                string prevKey = currentSceneKey;
                var unloadHandle = Addressables.UnloadSceneAsync(currentSceneHandle.Value, true);
                while (!unloadHandle.IsDone)
                {
                    yield return null;
                }

                currentSceneHandle = null;
                AddressableSceneEvents.TriggerSceneUnloaded(prevKey);
            }

            // Step 3: Load target scene additively
            AsyncOperationHandle<SceneInstance> targetLoadHandle = Addressables.LoadSceneAsync(addressableKey, LoadSceneMode.Additive, true);

            while (!targetLoadHandle.IsDone)
            {
                float progress = Mathf.Clamp01(targetLoadHandle.PercentComplete);
                AddressableSceneEvents.TriggerSceneLoadProgress(progress);
                yield return null;
            }

            if (targetLoadHandle.Status != AsyncOperationStatus.Succeeded)
            {
                string errorMsg = targetLoadHandle.OperationException != null
                    ? targetLoadHandle.OperationException.Message
                    : "Unknown error loading Addressable scene";

                Debug.LogError($"[AddressableSceneManager] Failed to load scene '{targetKey}': {errorMsg}");
                AddressableSceneEvents.TriggerSceneLoadFailed(targetKey, errorMsg);
                isTransitioning = false;

                if (fader != null)
                {
                    yield return fader.FadeInRoutine(activeFaderDuration);
                }

                currentTaskCompletionSource?.TrySetException(new Exception(errorMsg));
                currentTaskCompletionSource = null;
                yield break;
            }

            // Target scene loaded successfully
            currentSceneHandle = targetLoadHandle;
            currentSceneInstance = targetLoadHandle.Result;
            currentSceneKey = targetKey;

            // Set active scene so newly instantiated GameObjects and scene lighting/skybox take effect
            SceneManager.SetActiveScene(currentSceneInstance.Scene);

            // Step 4: Handle visual outro transition
            if (activeStyle == SceneTransitionStyle.LoadingScene && isLoadingSceneCurrentlyLoaded)
            {
                // Enforce minimum display time for loading scene to prevent jarring flash
                if (activeMinLoadingTime > 0f)
                {
                    float elapsed = Time.realtimeSinceStartup - transitionStartTime;
                    if (elapsed < activeMinLoadingTime)
                    {
                        yield return new WaitForSecondsRealtime(activeMinLoadingTime - elapsed);
                    }
                }

                // Unload loading scene
                if (loadingSceneHandle.HasValue && loadingSceneHandle.Value.IsValid())
                {
                    var unloadLoadingHandle = Addressables.UnloadSceneAsync(loadingSceneHandle.Value, true);
                    while (!unloadLoadingHandle.IsDone)
                    {
                        yield return null;
                    }

                    loadingSceneHandle = null;
                    isLoadingSceneCurrentlyLoaded = false;

                    if (currentSceneInstance.Scene.IsValid() && currentSceneInstance.Scene.isLoaded)
                    {
                        SceneManager.SetActiveScene(currentSceneInstance.Scene);
                    }
                }
            }
            else if (activeStyle == SceneTransitionStyle.ScreenFader && fader != null)
            {
                yield return fader.FadeInRoutine(activeFaderDuration);
            }

            isTransitioning = false;
            AddressableSceneEvents.TriggerSceneLoadProgress(1f);
            AddressableSceneEvents.TriggerSceneLoaded(targetKey, currentSceneInstance);

            currentTaskCompletionSource?.TrySetResult(currentSceneInstance);
            currentTaskCompletionSource = null;

            Debug.Log($"[AddressableSceneManager] Scene '{targetKey}' loaded successfully via {(matchedRule != null ? "custom rule" : "default")}.");
        }

        private object ResolveAddressableTarget(string key)
        {
            if (registryMap.TryGetValue(key, out var entry) && entry.sceneReference != null && entry.sceneReference.RuntimeKeyIsValid())
            {
                return entry.sceneReference;
            }

            // Fallback: direct string key if registered or valid address
            return key;
        }

        /// <summary>
        /// Registers a new scene entry programmatically at runtime.
        /// </summary>
        public void RegisterScene(string key, AssetReference sceneRef, string description = "")
        {
            if (string.IsNullOrEmpty(key) || sceneRef == null) return;
            var entry = new AddressableSceneEntry { key = key, sceneReference = sceneRef, description = description };
            registeredScenes.Add(entry);
            registryMap[key] = entry;
        }

        private void OnDestroy()
        {
            // Clean up handles if manager is destroyed
            if (currentSceneHandle.HasValue && currentSceneHandle.Value.IsValid())
            {
                Addressables.UnloadSceneAsync(currentSceneHandle.Value, true);
            }
            if (loadingSceneHandle.HasValue && loadingSceneHandle.Value.IsValid())
            {
                Addressables.UnloadSceneAsync(loadingSceneHandle.Value, true);
            }
        }
    }
}
