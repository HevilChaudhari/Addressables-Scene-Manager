#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace AddresablesSceneHandling.Editor
{
    [CustomEditor(typeof(AddressableSceneManager))]
    public class AddressableSceneManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty enableTransitionsProp;
        private SerializedProperty registeredScenesProp;
        private SerializedProperty transitionRulesProp;
        private SerializedProperty initialSceneKeyProp;
        private SerializedProperty loadInitialSceneOnStartProp;
        private SerializedProperty defaultTransitionStyleProp;
        private SerializedProperty defaultLoadingVisualTypeProp;
        private SerializedProperty loadingSceneReferenceProp;
        private SerializedProperty loadingPrefabReferenceProp;
        private SerializedProperty minimumLoadingTimeProp;
        private SerializedProperty smoothTransitionProp;
        private SerializedProperty smoothTransitionDurationProp;
        private SerializedProperty faderDurationProp;
        private SerializedProperty faderColorProp;

        private SerializedProperty currentSceneKeyProp;
        private SerializedProperty isTransitioningProp;
        private SerializedProperty isLoadingScreenActiveProp;

        private ReorderableList sceneList;
        private ReorderableList rulesList;
        private string testSceneKeyInput = "";

        private void OnEnable()
        {
            enableTransitionsProp = serializedObject.FindProperty("enableTransitions");
            registeredScenesProp = serializedObject.FindProperty("registeredScenes");
            transitionRulesProp = serializedObject.FindProperty("transitionRules");
            initialSceneKeyProp = serializedObject.FindProperty("initialSceneKey");
            loadInitialSceneOnStartProp = serializedObject.FindProperty("loadInitialSceneOnStart");
            defaultTransitionStyleProp = serializedObject.FindProperty("defaultTransitionStyle");
            defaultLoadingVisualTypeProp = serializedObject.FindProperty("defaultLoadingVisualType");
            loadingSceneReferenceProp = serializedObject.FindProperty("loadingSceneReference");
            loadingPrefabReferenceProp = serializedObject.FindProperty("loadingPrefabReference");
            minimumLoadingTimeProp = serializedObject.FindProperty("minimumLoadingTime");
            smoothTransitionProp = serializedObject.FindProperty("smoothTransition");
            smoothTransitionDurationProp = serializedObject.FindProperty("smoothTransitionDuration");
            faderDurationProp = serializedObject.FindProperty("faderDuration");
            faderColorProp = serializedObject.FindProperty("faderColor");

            currentSceneKeyProp = serializedObject.FindProperty("currentSceneKey");
            isTransitioningProp = serializedObject.FindProperty("isTransitioning");
            isLoadingScreenActiveProp = serializedObject.FindProperty("isLoadingScreenActive");

            InitializeSceneList();
            InitializeRulesList();
        }

        private void InitializeSceneList()
        {
            sceneList = new ReorderableList(serializedObject, registeredScenesProp, true, true, true, true)
            {
                drawHeaderCallback = (Rect rect) =>
                {
                    EditorGUI.LabelField(rect, "Registered Addressable Scenes (Key -> Scene Asset Reference)", EditorStyles.boldLabel);
                },
                elementHeightCallback = (int index) => EditorGUIUtility.singleLineHeight * 2 + 10,
                drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                {
                    var element = registeredScenesProp.GetArrayElementAtIndex(index);
                    var keyProp = element.FindPropertyRelative("key");
                    var sceneRefProp = element.FindPropertyRelative("sceneReference");
                    var descProp = element.FindPropertyRelative("description");

                    float lineHeight = EditorGUIUtility.singleLineHeight;
                    float padding = 2f;

                    float widthKey = Mathf.Min(rect.width * 0.35f, 150f);
                    float widthRef = rect.width - widthKey - 10f;

                    Rect keyRect = new Rect(rect.x, rect.y + padding, widthKey, lineHeight);
                    Rect refRect = new Rect(rect.x + widthKey + 8f, rect.y + padding, widthRef, lineHeight);
                    Rect descRect = new Rect(rect.x, rect.y + lineHeight + padding * 2, rect.width, lineHeight);

                    EditorGUI.PropertyField(keyRect, keyProp, GUIContent.none);
                    EditorGUI.PropertyField(refRect, sceneRefProp, GUIContent.none);
                    EditorGUI.PropertyField(descRect, descProp, new GUIContent("Notes/Desc"));
                }
            };
        }

        private void InitializeRulesList()
        {
            rulesList = new ReorderableList(serializedObject, transitionRulesProp, true, true, true, true)
            {
                drawHeaderCallback = (Rect rect) =>
                {
                    EditorGUI.LabelField(rect, "Transition Rules (From Scene ➔ To Scene Routing Matrix)", EditorStyles.boldLabel);
                },
                elementHeightCallback = (int index) =>
                {
                    var elem = transitionRulesProp.GetArrayElementAtIndex(index);
                    var styleProp = elem.FindPropertyRelative("transitionStyle");
                    var visualTypeProp = elem.FindPropertyRelative("loadingVisualType");
                    var customLoadingSceneProp = elem.FindPropertyRelative("customLoadingScene");
                    var customLoadingPrefabProp = elem.FindPropertyRelative("customLoadingPrefab");
                    var style = (SceneTransitionStyle)styleProp.enumValueIndex;

                    float lineHeight = EditorGUIUtility.singleLineHeight;
                    float spacing = 4f;

                    // Row 1 (From -> To) + Row 2 (Style)
                    float height = (lineHeight + spacing) * 2;

                    if (style == SceneTransitionStyle.LoadingScene)
                    {
                        // Visual Type row
                        height += lineHeight + spacing;

                        var vType = (LoadingVisualType)visualTypeProp.enumValueIndex;
                        float refPropHeight = vType == LoadingVisualType.Scene
                            ? EditorGUI.GetPropertyHeight(customLoadingSceneProp, true)
                            : EditorGUI.GetPropertyHeight(customLoadingPrefabProp, true);

                        // Ref prop + Min Time + Smooth transition
                        height += refPropHeight + spacing + (lineHeight + spacing) * 2;
                    }
                    else if (style == SceneTransitionStyle.ScreenFader)
                    {
                        height += lineHeight + spacing;
                    }

                    return height + 8f;
                },
                drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                {
                    var element = transitionRulesProp.GetArrayElementAtIndex(index);
                    var fromProp = element.FindPropertyRelative("fromSceneKey");
                    var toProp = element.FindPropertyRelative("toSceneKey");
                    var styleProp = element.FindPropertyRelative("transitionStyle");
                    var visualTypeProp = element.FindPropertyRelative("loadingVisualType");
                    var customLoadingSceneProp = element.FindPropertyRelative("customLoadingScene");
                    var customLoadingPrefabProp = element.FindPropertyRelative("customLoadingPrefab");
                    var minTimeProp = element.FindPropertyRelative("customMinimumLoadingTime");
                    var smoothProp = element.FindPropertyRelative("smoothTransition");
                    var smoothDurProp = element.FindPropertyRelative("customSmoothTransitionDuration");
                    var faderDurProp = element.FindPropertyRelative("faderDuration");
                    var faderColorProp = element.FindPropertyRelative("faderColor");

                    float lineHeight = EditorGUIUtility.singleLineHeight;
                    float spacing = 4f;
                    float y = rect.y + 4f;

                    // Row 1: [From Scene] ➔ [To Scene]
                    float halfWidth = (rect.width - 25f) * 0.5f;
                    Rect fromRect = new Rect(rect.x, y, halfWidth, lineHeight);
                    Rect arrowRect = new Rect(rect.x + halfWidth, y, 25f, lineHeight);
                    Rect toRect = new Rect(rect.x + halfWidth + 25f, y, halfWidth, lineHeight);

                    EditorGUI.PropertyField(fromRect, fromProp, GUIContent.none);
                    GUI.Label(arrowRect, " ➔ ", EditorStyles.boldLabel);
                    EditorGUI.PropertyField(toRect, toProp, GUIContent.none);

                    // Row 2: Transition Style
                    y += lineHeight + spacing;
                    Rect styleRect = new Rect(rect.x, y, rect.width, lineHeight);
                    EditorGUI.PropertyField(styleRect, styleProp, new GUIContent("Style"));

                    // Row 3+: Options based on style
                    var style = (SceneTransitionStyle)styleProp.enumValueIndex;
                    if (style == SceneTransitionStyle.LoadingScene)
                    {
                        y += lineHeight + spacing;
                        Rect vTypeRect = new Rect(rect.x, y, rect.width, lineHeight);
                        EditorGUI.PropertyField(vTypeRect, visualTypeProp, new GUIContent("Visual Type"));

                        var vType = (LoadingVisualType)visualTypeProp.enumValueIndex;
                        y += lineHeight + spacing;

                        if (vType == LoadingVisualType.Scene)
                        {
                            float loadPropHeight = EditorGUI.GetPropertyHeight(customLoadingSceneProp, true);
                            Rect loadRefRect = new Rect(rect.x, y, rect.width, loadPropHeight);
                            EditorGUI.PropertyField(loadRefRect, customLoadingSceneProp, new GUIContent("Custom Loading Scene"), true);
                            y += loadPropHeight + spacing;
                        }
                        else
                        {
                            float prefabPropHeight = EditorGUI.GetPropertyHeight(customLoadingPrefabProp, true);
                            Rect prefabRefRect = new Rect(rect.x, y, rect.width, prefabPropHeight);
                            EditorGUI.PropertyField(prefabRefRect, customLoadingPrefabProp, new GUIContent("Custom Loading Prefab"), true);
                            y += prefabPropHeight + spacing;
                        }

                        Rect minTimeRect = new Rect(rect.x, y, rect.width, lineHeight);
                        EditorGUI.PropertyField(minTimeRect, minTimeProp, new GUIContent("Min Loading Time (s)"));

                        y += lineHeight + spacing;
                        float halfSmooth = (rect.width - 10f) * 0.5f;
                        Rect smoothRect = new Rect(rect.x, y, halfSmooth, lineHeight);
                        Rect smoothDurRect = new Rect(rect.x + halfSmooth + 10f, y, halfSmooth, lineHeight);
                        EditorGUI.PropertyField(smoothRect, smoothProp, new GUIContent("Smooth Fade"));
                        if (smoothProp.boolValue)
                        {
                            EditorGUI.PropertyField(smoothDurRect, smoothDurProp, GUIContent.none);
                        }
                    }
                    else if (style == SceneTransitionStyle.ScreenFader)
                    {
                        y += lineHeight + spacing;
                        float halfOptWidth = (rect.width - 10f) * 0.5f;
                        Rect durRect = new Rect(rect.x, y, halfOptWidth, lineHeight);
                        Rect colRect = new Rect(rect.x + halfOptWidth + 10f, y, halfOptWidth, lineHeight);
                        EditorGUI.PropertyField(durRect, faderDurProp, new GUIContent("Duration (s)"));
                        EditorGUI.PropertyField(colRect, faderColorProp, new GUIContent("Color"));
                    }
                }
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(6);
            DrawStatusCard();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Transitions Master Control", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(enableTransitionsProp, new GUIContent("Enable Transitions", "When disabled, all scenes load instantly without internal transitions, allowing third-party tools or external scripts to manage transitions."));
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Startup Setup", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(loadInitialSceneOnStartProp, new GUIContent("Load Initial Scene On Start"));
                EditorGUILayout.PropertyField(initialSceneKeyProp, new GUIContent("Initial Scene Key"));
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Scene Registry", EditorStyles.boldLabel);
            sceneList.DoLayoutList();

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(4);
            if (GUILayout.Button("⚡ Generate C# Scene Keys Constants", GUILayout.Height(26)))
            {
                GenerateSceneKeysConstants();
            }

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Transition Routing Matrix (From ➔ To Rules)", EditorStyles.boldLabel);
            rulesList.DoLayoutList();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Default Fallback Transition Settings", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(defaultTransitionStyleProp, new GUIContent("Fallback Transition Style"));

                var currentStyle = (SceneTransitionStyle)defaultTransitionStyleProp.enumValueIndex;
                if (currentStyle == SceneTransitionStyle.LoadingScene)
                {
                    EditorGUILayout.PropertyField(defaultLoadingVisualTypeProp, new GUIContent("Loading Visual Type"));

                    var visualType = (LoadingVisualType)defaultLoadingVisualTypeProp.enumValueIndex;
                    if (visualType == LoadingVisualType.Scene)
                    {
                        EditorGUILayout.PropertyField(loadingSceneReferenceProp, new GUIContent("Fallback Loading Scene"));
                    }
                    else
                    {
                        EditorGUILayout.PropertyField(loadingPrefabReferenceProp, new GUIContent("Fallback Loading Prefab"));
                    }

                    EditorGUILayout.PropertyField(minimumLoadingTimeProp, new GUIContent("Min Loading Display Time (s)"));

                    EditorGUILayout.PropertyField(smoothTransitionProp, new GUIContent("Smooth Transition", "Smoothly fades between the scene and loading screen to prevent sudden popping."));
                    if (smoothTransitionProp.boolValue)
                    {
                        EditorGUILayout.PropertyField(smoothTransitionDurationProp, new GUIContent("Smooth Transition Duration (s)"));
                    }
                }
                else if (currentStyle == SceneTransitionStyle.ScreenFader)
                {
                    EditorGUILayout.PropertyField(faderDurationProp, new GUIContent("Fallback Fader Duration (s)"));
                    EditorGUILayout.PropertyField(faderColorProp, new GUIContent("Fallback Fader Color"));
                }
                else if (currentStyle == SceneTransitionStyle.DirectInstant)
                {
                    EditorGUILayout.HelpBox("Direct Instant: Swaps scenes directly without loading screen or screen fade.", MessageType.Info);
                }
                else if (currentStyle == SceneTransitionStyle.None)
                {
                    EditorGUILayout.HelpBox("None: Transitions are completely disabled. External scripts can hook into AddressableSceneEvents to run their own custom transitions.", MessageType.Info);
                }
            }

            serializedObject.ApplyModifiedProperties();

            // Rebuild registry if user modified list
            if (GUI.changed && Application.isPlaying)
            {
                var mgr = (AddressableSceneManager)target;
                mgr.RebuildRegistry();
            }

            // Runtime Testing Utility
            if (Application.isPlaying)
            {
                DrawRuntimeControlSection();
            }
        }

        private void DrawStatusCard()
        {
            Color originalBg = GUI.backgroundColor;
            GUI.backgroundColor = isTransitioningProp.boolValue ? new Color(1f, 0.85f, 0.5f) : new Color(0.85f, 0.95f, 0.85f);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUI.backgroundColor = originalBg;
                EditorGUILayout.LabelField("Scene Manager Runtime Status", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Current Active Scene Key:", string.IsNullOrEmpty(currentSceneKeyProp.stringValue) ? "(None / Bootstrap)" : currentSceneKeyProp.stringValue);
                EditorGUILayout.LabelField("Is Transitioning:", isTransitioningProp.boolValue ? "YES (Loading in progress)" : "NO (Idle)");
                EditorGUILayout.LabelField("Loading Screen Active:", isLoadingScreenActiveProp.boolValue ? "YES" : "NO");
            }
        }

        private void DrawRuntimeControlSection()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Runtime Scene Switcher (Play Mode)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.BeginHorizontal();
                testSceneKeyInput = EditorGUILayout.TextField("Scene Key to Load", testSceneKeyInput);
                if (GUILayout.Button("Load via Event", GUILayout.Width(130)))
                {
                    AddressableSceneEvents.LoadScene(testSceneKeyInput);
                }
                EditorGUILayout.EndHorizontal();

                // Quick buttons for registered keys
                EditorGUILayout.LabelField("Quick Buttons from Registry:", EditorStyles.miniBoldLabel);
                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < registeredScenesProp.arraySize; i++)
                {
                    var elem = registeredScenesProp.GetArrayElementAtIndex(i);
                    string key = elem.FindPropertyRelative("key").stringValue;
                    if (!string.IsNullOrEmpty(key))
                    {
                        if (GUILayout.Button(key))
                        {
                            AddressableSceneEvents.LoadScene(key);
                        }
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private void GenerateSceneKeysConstants()
        {
            GUIUtility.keyboardControl = 0;
            GUIUtility.hotControl = 0;
            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();

            var keys = new System.Collections.Generic.List<string>();
            for (int i = 0; i < registeredScenesProp.arraySize; i++)
            {
                var elem = registeredScenesProp.GetArrayElementAtIndex(i);
                string key = elem.FindPropertyRelative("key").stringValue;
                if (!string.IsNullOrWhiteSpace(key) && !keys.Contains(key))
                {
                    keys.Add(key.Trim());
                }
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("//------------------------------------------------------------------------------");
            sb.AppendLine("// <auto-generated>");
            sb.AppendLine("//     This code was auto-generated by AddressableSceneManagerEditor.");
            sb.AppendLine("//     Do not modify manually.");
            sb.AppendLine("// </auto-generated>");
            sb.AppendLine("//------------------------------------------------------------------------------");
            sb.AppendLine();
            sb.AppendLine("namespace AddresablesSceneHandling");
            sb.AppendLine("{");
            sb.AppendLine("    public static class AddressableSceneKeys");
            sb.AppendLine("    {");

            foreach (var key in keys)
            {
                string identifier = System.Text.RegularExpressions.Regex.Replace(key, @"[^a-zA-Z0-9_]", "_");
                if (char.IsDigit(identifier[0]))
                {
                    identifier = "_" + identifier;
                }
                sb.AppendLine($"        public const string {identifier} = \"{key}\";");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");

            // Locate directory dynamically so it works whether package is inside Assets or Packages folder
            string scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
            string editorDir = System.IO.Path.GetDirectoryName(scriptPath);
            string scriptsDir = System.IO.Path.GetDirectoryName(editorDir); // Go up from Editor/ to Scripts/

            string targetDir = !string.IsNullOrEmpty(scriptsDir) && System.IO.Directory.Exists(scriptsDir)
                ? scriptsDir
                : "Assets/_AddresablesSceneHandling/Scripts";

            if (!System.IO.Directory.Exists(targetDir))
            {
                System.IO.Directory.CreateDirectory(targetDir);
            }

            string filePath = System.IO.Path.Combine(targetDir, "AddressableSceneKeys.cs");
            System.IO.File.WriteAllText(filePath, sb.ToString());
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Scene Keys Generated", $"Generated {keys.Count} scene constants into:\n{filePath}", "OK");
            Debug.Log($"[AddressableSceneManagerEditor] Successfully generated Scene Keys to {filePath}");
        }
    }
}
#endif
