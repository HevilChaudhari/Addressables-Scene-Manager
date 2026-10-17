#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AddresablesSceneHandling.Editor
{
    [CustomPropertyDrawer(typeof(AddressableSceneKeyAttribute))]
    public class AddressableSceneKeyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var keys = GetRegisteredSceneKeys(property);

            if (keys.Count == 0)
            {
                // Fallback to normal text field if manager isn't found or has no keys yet
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            // Prepare list with custom option
            var optionsList = new List<string> { "<Any>" };
            optionsList.AddRange(keys);

            int selectedIndex = 0;
            string currentValue = property.stringValue;

            if (!string.IsNullOrEmpty(currentValue) && currentValue != "<Any>")
            {
                int foundIndex = optionsList.IndexOf(currentValue);
                if (foundIndex >= 0)
                {
                    selectedIndex = foundIndex;
                }
                else
                {
                    // If it has a custom value not in list, add it dynamically so it doesn't get wiped
                    optionsList.Add($"[Custom] {currentValue}");
                    selectedIndex = optionsList.Count - 1;
                }
            }

            EditorGUI.BeginChangeCheck();
            int newIndex = EditorGUI.Popup(position, label.text, selectedIndex, optionsList.ToArray());
            if (EditorGUI.EndChangeCheck())
            {
                if (newIndex == 0)
                {
                    property.stringValue = string.Empty;
                }
                else if (newIndex < optionsList.Count && !optionsList[newIndex].StartsWith("[Custom] "))
                {
                    property.stringValue = optionsList[newIndex];
                }
            }
        }

        private List<string> GetRegisteredSceneKeys(SerializedProperty property)
        {
            var keys = new List<string>();

            // 1. If property is on AddressableSceneManager itself, read directly from serializedObject
            if (property.serializedObject.targetObject is AddressableSceneManager managerTarget)
            {
                var registeredScenesProp = property.serializedObject.FindProperty("registeredScenes");
                if (registeredScenesProp != null && registeredScenesProp.isArray)
                {
                    for (int i = 0; i < registeredScenesProp.arraySize; i++)
                    {
                        var elem = registeredScenesProp.GetArrayElementAtIndex(i);
                        string k = elem.FindPropertyRelative("key").stringValue;
                        if (!string.IsNullOrWhiteSpace(k) && !keys.Contains(k))
                        {
                            keys.Add(k);
                        }
                    }
                    if (keys.Count > 0) return keys;
                }
            }

            // 2. Try to find active manager in open scene
            var manager = Object.FindObjectOfType<AddressableSceneManager>();
            if (manager != null)
            {
                var so = new SerializedObject(manager);
                var regProp = so.FindProperty("registeredScenes");
                if (regProp != null && regProp.isArray)
                {
                    for (int i = 0; i < regProp.arraySize; i++)
                    {
                        var elem = regProp.GetArrayElementAtIndex(i);
                        string k = elem.FindPropertyRelative("key").stringValue;
                        if (!string.IsNullOrWhiteSpace(k) && !keys.Contains(k))
                        {
                            keys.Add(k);
                        }
                    }
                }
                if (keys.Count > 0) return keys;
            }

            // Fallback: search prefabs in project if not in open scene
            if (keys.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:Prefab");
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go != null)
                    {
                        var prefabMgr = go.GetComponent<AddressableSceneManager>();
                        if (prefabMgr != null)
                        {
                            foreach (var entry in prefabMgr.RegisteredScenes)
                            {
                                if (entry != null && !string.IsNullOrWhiteSpace(entry.key) && !keys.Contains(entry.key))
                                {
                                    keys.Add(entry.key);
                                }
                            }
                            if (keys.Count > 0) break;
                        }
                    }
                }
            }

            return keys;
        }
    }
}
#endif
