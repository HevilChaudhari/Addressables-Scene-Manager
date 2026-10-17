using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Represents a configured scene mapping with a user-friendly Key and an Addressable scene reference.
    /// </summary>
    [Serializable]
    public class AddressableSceneEntry
    {
        [Tooltip("The unique alias / identifier used across code to load this scene (e.g., 'MainMenu', 'Gameplay', 'SceneA').")]
        public string key;

        [Tooltip("Addressable reference to the scene asset.")]
        public AssetReference sceneReference;

        [Tooltip("Optional description or notes for team members.")]
        public string description;

        public bool IsValid => !string.IsNullOrEmpty(key) && sceneReference != null && sceneReference.RuntimeKeyIsValid();
    }
}
