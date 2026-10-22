using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Defines transition behavior and loading style between two specific scenes (From -> To).
    /// </summary>
    [Serializable]
    public class SceneTransitionRule
    {
        [Tooltip("The source scene key. Leave empty or '<Any>' to match any starting scene.")]
        [AddressableSceneKey]
        public string fromSceneKey = "";

        [Tooltip("The destination scene key. Leave empty or '<Any>' to match any target scene.")]
        [AddressableSceneKey]
        public string toSceneKey = "";

        [Tooltip("Transition style to use for this specific route. Choose None if you want external scripts or other systems to handle transitions.")]
        public SceneTransitionStyle transitionStyle = SceneTransitionStyle.LoadingScene;

        [Tooltip("Visual representation type for loading: full Additive Scene or UI Prefab on Canvas.")]
        public LoadingVisualType loadingVisualType = LoadingVisualType.Scene;

        [Tooltip("Custom Addressable loading scene for this route. If left empty, uses the default loading scene.")]
        public AssetReference customLoadingScene;

        [Tooltip("Custom Addressable loading UI prefab for this route. If left empty, uses the default loading prefab.")]
        public AssetReference customLoadingPrefab;

        [Tooltip("Minimum duration in seconds to display this loading scene.")]
        [Range(0f, 3f)]
        public float customMinimumLoadingTime = 0.5f;

        [Tooltip("Smoothly fade transition between the previous scene, loading screen, and next scene.")]
        public bool smoothTransition = true;

        [Tooltip("Duration of the smooth alpha cross-fade between scenes and loading screen.")]
        [Range(0.05f, 1f)]
        public float customSmoothTransitionDuration = 0.25f;

        [Tooltip("Duration of fade out and fade in when using ScreenFader style.")]
        [Range(0.1f, 2f)]
        public float faderDuration = 0.35f;

        [Tooltip("Color of screen fader (e.g., Black for normal transition, White for flash/portal).")]
        public Color faderColor = Color.black;

        [Tooltip("Optional notes or description for designers.")]
        public string description = "";
    }
}
