using UnityEngine;
using UnityEngine.UI;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Attach to any UI Button or trigger GameObject to request Addressable scene transitions.
    /// Can be used from any scene or script without needing a direct reference to the manager.
    /// </summary>
    public class SceneTransitionTrigger : MonoBehaviour
    {
        [Tooltip("The registered Key of the scene to load.")]
        [AddressableSceneKey]
        [SerializeField] private string targetSceneKey = "SceneA";

        [Tooltip("Override transition style. If set to Default, uses the global manager setting.")]
        [SerializeField] private bool overrideTransitionStyle = false;

        [Tooltip("Specific style to use if override is enabled.")]
        [SerializeField] private SceneTransitionStyle transitionStyle = SceneTransitionStyle.LoadingScene;

        [Tooltip("Optional Button reference. If left null, searches on the same GameObject.")]
        [SerializeField] private Button triggerButton;

        private void Awake()
        {
            if (triggerButton == null)
            {
                triggerButton = GetComponent<Button>();
            }

            if (triggerButton != null)
            {
                triggerButton.onClick.AddListener(TriggerLoad);
            }
        }

        public void TriggerLoad()
        {
            if (string.IsNullOrEmpty(targetSceneKey))
            {
                Debug.LogWarning("[SceneTransitionTrigger] Target scene key is empty!", this);
                return;
            }

            Debug.Log($"[SceneTransitionTrigger] Triggering load for scene key: '{targetSceneKey}'");
            if (overrideTransitionStyle)
            {
                AddressableSceneEvents.LoadScene(targetSceneKey, transitionStyle);
            }
            else
            {
                AddressableSceneEvents.LoadScene(targetSceneKey);
            }
        }

        public void SetTargetKeyAndLoad(string key)
        {
            targetSceneKey = key;
            TriggerLoad();
        }
    }
}
