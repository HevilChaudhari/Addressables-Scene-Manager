using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Lightweight canvas screen fader for smooth scene transitions (fade to black / alpha wipe).
    /// Can be spawned automatically by AddressableSceneManager or placed in Bootstrap scene.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SceneFader : MonoBehaviour
    {
        public static SceneFader Instance { get; private set; }

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GraphicRaycaster graphicRaycaster;
        [SerializeField] private Image fadeImage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (graphicRaycaster == null) graphicRaycaster = GetComponent<GraphicRaycaster>();

            // Start transparent and non-blocking
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }

        public void SetFadeColor(Color color)
        {
            if (fadeImage != null)
            {
                fadeImage.color = color;
            }
        }

        public IEnumerator FadeOutRoutine(float duration)
        {
            if (canvasGroup == null) yield break;

            canvasGroup.blocksRaycasts = true;
            float elapsed = 0f;
            float startAlpha = canvasGroup.alpha;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, duration > 0 ? elapsed / duration : 1f);
                yield return null;
            }

            canvasGroup.alpha = 1f;
        }

        public IEnumerator FadeInRoutine(float duration)
        {
            if (canvasGroup == null) yield break;

            float elapsed = 0f;
            float startAlpha = canvasGroup.alpha;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, duration > 0 ? elapsed / duration : 1f);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        /// <summary>
        /// Creates a default runtime fader if none exists in the scene.
        /// </summary>
        public static SceneFader CreateDefaultFader()
        {
            if (Instance != null) return Instance;

            var go = new GameObject("Runtime_SceneFader");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767; // Top-most rendering

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            go.AddComponent<GraphicRaycaster>();
            var group = go.AddComponent<CanvasGroup>();

            var imgGo = new GameObject("FadeImage");
            imgGo.transform.SetParent(go.transform, false);
            var rect = imgGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            var img = imgGo.AddComponent<Image>();
            img.color = Color.black;

            var fader = go.AddComponent<SceneFader>();
            fader.canvasGroup = group;
            fader.fadeImage = img;

            return fader;
        }
    }
}
