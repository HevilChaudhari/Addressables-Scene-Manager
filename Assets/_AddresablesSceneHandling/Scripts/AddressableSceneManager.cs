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

        [Header("Transitions Configuration")]
        [Tooltip("Master switch to enable or disable built-in transitions. When false, scenes load directly without visual interruptions so external scripts/plugins can manage custom transitions.")]
        [SerializeField] private bool enableTransitions = true;

        [Header("Default Transition Settings (Fallback)")]
        [Tooltip("Default transition style used when no specific routing rule matches.")]
        [SerializeField] private SceneTransitionStyle defaultTransitionStyle = SceneTransitionStyle.LoadingScene;

        [Tooltip("Choose whether the loading screen is an Additive Scene or a UI Prefab instantiated onto an overlay Canvas.")]
        [SerializeField] private LoadingVisualType defaultLoadingVisualType = LoadingVisualType.Scene;

        [Tooltip("Default Addressable loading scene.")]
        [SerializeField] private AssetReference loadingSceneReference;

        [Tooltip("Default Addressable loading UI prefab.")]
        [SerializeField] private AssetReference loadingPrefabReference;

        [Tooltip("Minimum time in seconds to display the loading screen so it doesn't flicker on rapid loads. The next scene will NOT activate until this duration is reached.")]
        [Range(0f, 10f)]
        [SerializeField] private float minimumLoadingTime = 0.5f;

        [Tooltip("Smoothly fade transition between the previous scene, loading screen, and next scene to avoid sudden popping/cuts.")]
        [SerializeField] private bool smoothTransition = true;

        [Tooltip("Duration of the smooth alpha cross-fade between scenes and loading screen.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float smoothTransitionDuration = 0.25f;

        [Tooltip("Duration of fade-out and fade-in when using ScreenFader style.")]
        [Range(0.1f, 2f)]
        [SerializeField] private float faderDuration = 0.35f;

        [Tooltip("Color of screen fade overlay (usually black).")]
        [SerializeField] private Color faderColor = Color.black;

        [Header("Runtime Status (Read-Only)")]
        [SerializeField] private string currentSceneKey = string.Empty;
        [SerializeField] private bool isTransitioning = false;
        [SerializeField] private bool isLoadingScreenActive = false;

        // Current Active Content Scene Trackers
        private AsyncOperationHandle<SceneInstance>? currentSceneHandle;
        private SceneInstance currentSceneInstance;

        // Loading Scene Trackers
        private AsyncOperationHandle<SceneInstance>? loadingSceneHandle;
        private SceneInstance loadingSceneInstance;

        // Loading Prefab Trackers
        private AsyncOperationHandle<GameObject>? loadingPrefabHandle;
        private GameObject loadingPrefabGameObject;
        private Canvas loadingOverlayCanvas;

        // Fast Lookup Dictionary
        private readonly Dictionary<string, AddressableSceneEntry> registryMap = new Dictionary<string, AddressableSceneEntry>(StringComparer.OrdinalIgnoreCase);

        // Async Task Completion Source for awaitable loads
        private TaskCompletionSource<SceneInstance> currentTaskCompletionSource;

        // Public Accessors
        public bool EnableTransitions
        {
            get => enableTransitions;
            set => enableTransitions = value;
        }
        public string CurrentSceneKey => currentSceneKey;
        public bool IsTransitioning => isTransitioning;
        public bool IsLoadingScreenActive => isLoadingScreenActive;
        [Obsolete("Use IsLoadingScreenActive instead.")]
        public bool IsLoadingSceneCurrentlyLoaded => isLoadingScreenActive;
        public SceneTransitionStyle DefaultTransitionStyle
        {
            get => defaultTransitionStyle;
            set => defaultTransitionStyle = value;
        }
        public LoadingVisualType DefaultLoadingVisualType
        {
            get => defaultLoadingVisualType;
            set => defaultLoadingVisualType = value;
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

            // If global transitions are disabled, active style is forced to None
            SceneTransitionStyle activeStyle;
            if (!enableTransitions)
            {
                activeStyle = SceneTransitionStyle.None;
            }
            else
            {
                activeStyle = styleOverride ?? (matchedRule != null ? matchedRule.transitionStyle : defaultTransitionStyle);
            }

            LoadingVisualType activeVisualType = matchedRule != null ? matchedRule.loadingVisualType : defaultLoadingVisualType;

            AssetReference activeLoadingScene = (matchedRule != null && matchedRule.customLoadingScene != null && matchedRule.customLoadingScene.RuntimeKeyIsValid())
                ? matchedRule.customLoadingScene
                : loadingSceneReference;

            AssetReference activeLoadingPrefab = (matchedRule != null && matchedRule.customLoadingPrefab != null && matchedRule.customLoadingPrefab.RuntimeKeyIsValid())
                ? matchedRule.customLoadingPrefab
                : loadingPrefabReference;

            float activeMinLoadingTime = (matchedRule != null && matchedRule.customMinimumLoadingTime >= 0)
                ? matchedRule.customMinimumLoadingTime
                : minimumLoadingTime;

            float activeFaderDuration = (matchedRule != null && matchedRule.faderDuration > 0)
                ? matchedRule.faderDuration
                : faderDuration;

            Color activeFaderColor = matchedRule != null ? matchedRule.faderColor : faderColor;

            bool activeSmoothTransition = matchedRule != null ? matchedRule.smoothTransition : smoothTransition;
            float activeSmoothDuration = (matchedRule != null && matchedRule.customSmoothTransitionDuration > 0)
                ? matchedRule.customSmoothTransitionDuration
                : smoothTransitionDuration;

            // Step 1: Handle visual intro transition (Loading Screen or Screen Fader)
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
                if (activeVisualType == LoadingVisualType.Scene)
                {
                    bool hasLoadingRef = activeLoadingScene != null && activeLoadingScene.RuntimeKeyIsValid();
                    if (hasLoadingRef && !isLoadingScreenActive)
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
                            isLoadingScreenActive = true;
                            SceneManager.SetActiveScene(loadingSceneInstance.Scene);

                            if (activeSmoothTransition)
                            {
                                fader = SceneFader.Instance ?? SceneFader.CreateDefaultFader();
                                if (fader != null)
                                {
                                    // Smoothly reveal loading screen from previous scene
                                    yield return fader.FadeOutRoutine(activeSmoothDuration * 0.5f);
                                    yield return fader.FadeInRoutine(activeSmoothDuration * 0.5f);
                                }
                            }
                        }
                        else
                        {
                            Debug.LogWarning("[AddressableSceneManager] Loading scene failed to load additively. Proceeding without it.");
                        }
                    }
                }
                else if (activeVisualType == LoadingVisualType.Prefab)
                {
                    bool hasPrefabRef = activeLoadingPrefab != null && activeLoadingPrefab.RuntimeKeyIsValid();
                    if (hasPrefabRef && !isLoadingScreenActive)
                    {
                        EnsureLoadingOverlayCanvas();

                        var loadPrefabHandle = Addressables.InstantiateAsync(activeLoadingPrefab, loadingOverlayCanvas.transform);
                        while (!loadPrefabHandle.IsDone)
                        {
                            yield return null;
                        }

                        if (loadPrefabHandle.Status == AsyncOperationStatus.Succeeded)
                        {
                            loadingPrefabHandle = loadPrefabHandle;
                            loadingPrefabGameObject = loadPrefabHandle.Result;
                            isLoadingScreenActive = true;

                            if (activeSmoothTransition)
                            {
                                yield return FadeCanvasGroupRoutine(loadingPrefabGameObject, 0f, 1f, activeSmoothDuration);
                            }
                        }
                        else
                        {
                            Debug.LogWarning("[AddressableSceneManager] Loading prefab failed to instantiate. Proceeding without it.");
                        }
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

            // Step 3: Load target scene with activateOnLoad = false (deferred activation)
            // This guarantees the scene does NOT run Awake/Start or display until loading time has elapsed!
            AsyncOperationHandle<SceneInstance> targetLoadHandle = Addressables.LoadSceneAsync(addressableKey, LoadSceneMode.Additive, false);

            while (!targetLoadHandle.IsDone)
            {
                // When activateOnLoad is false, PercentComplete reaches 1.0 when downloading/loading into memory finishes
                // and the handle is ready to be activated.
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
                DismissLoadingScreen();

                currentTaskCompletionSource?.TrySetException(new Exception(errorMsg));
                currentTaskCompletionSource = null;
                yield break;
            }

            // Step 4: Enforce minimum loading timer BEFORE activating the target scene
            if (activeStyle == SceneTransitionStyle.LoadingScene && isLoadingScreenActive && activeMinLoadingTime > 0f)
            {
                float elapsed = Time.realtimeSinceStartup - transitionStartTime;
                while (elapsed < activeMinLoadingTime)
                {
                    yield return null;
                    elapsed = Time.realtimeSinceStartup - transitionStartTime;
                }
            }

            // Step 5: Now that targetLoadHandle.IsDone == true AND minimum time elapsed, activate the scene
            AddressableSceneEvents.TriggerSceneLoadProgress(0.95f);
            var activateOp = targetLoadHandle.Result.ActivateAsync();
            if (activateOp != null)
            {
                while (!activateOp.isDone)
                {
                    yield return null;
                }
            }

            // Target scene loaded & activated successfully
            currentSceneHandle = targetLoadHandle;
            currentSceneInstance = targetLoadHandle.Result;
            currentSceneKey = targetKey;

            // Set active scene so newly instantiated GameObjects and scene lighting/skybox take effect
            SceneManager.SetActiveScene(currentSceneInstance.Scene);

            // Step 6: Dismiss Loading Screen or Fade back in
            if (activeStyle == SceneTransitionStyle.LoadingScene && isLoadingScreenActive)
            {
                yield return DismissLoadingScreenRoutine(activeSmoothTransition, activeSmoothDuration);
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

        private void EnsureLoadingOverlayCanvas()
        {
            if (loadingOverlayCanvas != null) return;

            var canvasGo = new GameObject("[AddressableLoadingOverlayCanvas]");
            DontDestroyOnLoad(canvasGo);
            loadingOverlayCanvas = canvasGo.AddComponent<Canvas>();
            loadingOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            loadingOverlayCanvas.sortingOrder = 32760; // Render on top of everything

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }

        private IEnumerator DismissLoadingScreenRoutine(bool smooth, float duration)
        {
            if (smooth && duration > 0f)
            {
                // Smooth fade out of loading visual
                if (loadingPrefabGameObject != null)
                {
                    yield return FadeCanvasGroupRoutine(loadingPrefabGameObject, 1f, 0f, duration);
                }
                else
                {
                    var fader = SceneFader.Instance ?? SceneFader.CreateDefaultFader();
                    if (fader != null)
                    {
                        yield return fader.FadeOutRoutine(duration * 0.5f);
                    }
                }
            }

            // Unload loading prefab if active
            if (loadingPrefabHandle.HasValue && loadingPrefabHandle.Value.IsValid())
            {
                Addressables.ReleaseInstance(loadingPrefabGameObject);
                loadingPrefabHandle = null;
                loadingPrefabGameObject = null;
            }

            // Unload loading scene if active
            if (loadingSceneHandle.HasValue && loadingSceneHandle.Value.IsValid())
            {
                var unloadLoadingHandle = Addressables.UnloadSceneAsync(loadingSceneHandle.Value, true);
                while (!unloadLoadingHandle.IsDone)
                {
                    yield return null;
                }

                loadingSceneHandle = null;
            }

            isLoadingScreenActive = false;

            if (currentSceneInstance.Scene.IsValid() && currentSceneInstance.Scene.isLoaded)
            {
                SceneManager.SetActiveScene(currentSceneInstance.Scene);
            }

            if (smooth && duration > 0f)
            {
                var fader = SceneFader.Instance;
                if (fader != null)
                {
                    yield return fader.FadeInRoutine(duration * 0.5f);
                }
            }
        }

        private IEnumerator FadeCanvasGroupRoutine(GameObject target, float fromAlpha, float toAlpha, float duration)
        {
            if (target == null) yield break;

            var cg = target.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = target.AddComponent<CanvasGroup>();
            }

            cg.alpha = fromAlpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = duration > 0f ? elapsed / duration : 1f;
                if (cg != null)
                {
                    cg.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
                }
                yield return null;
            }

            if (cg != null)
            {
                cg.alpha = toAlpha;
            }
        }

        private void DismissLoadingScreen()
        {
            if (loadingPrefabHandle.HasValue && loadingPrefabHandle.Value.IsValid())
            {
                Addressables.ReleaseInstance(loadingPrefabGameObject);
                loadingPrefabHandle = null;
                loadingPrefabGameObject = null;
            }

            if (loadingSceneHandle.HasValue && loadingSceneHandle.Value.IsValid())
            {
                Addressables.UnloadSceneAsync(loadingSceneHandle.Value, true);
                loadingSceneHandle = null;
            }

            isLoadingScreenActive = false;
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
            DismissLoadingScreen();
        }
    }
}
