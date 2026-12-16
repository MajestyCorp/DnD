using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DnD.Editor
{
    internal static class LocalizationChecks
    {
        private static readonly Regex Parameter = new Regex(@"\{(\d+)[^}]*\}");

        [MenuItem("Tools/Localization/Validate Translations")]
        private static void Validate()
        {
            var languages = new Dictionary<string, Dictionary<string, string>>();
            foreach (var file in Resources.LoadAll<TextAsset>("Localization"))
            {
                try
                {
                    var json = JObject.Parse(file.text, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    var entries = new Dictionary<string, string>();
                    foreach (var property in json.Properties())
                    {
                        if (property.Value.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)property.Value))
                            throw new FormatException("Missing text for " + property.Name);
                        var value = (string)property.Value;
                        var indices = Parameter.Matches(value).Cast<Match>().Select(m => m.Groups[1].Value).OrderBy(x => x);
                        string.Format(value, new object[16]);
                        entries.Add(property.Name, string.Join(",", indices));
                    }
                    languages.Add(file.name, entries);
                }
                catch (Exception error)
                {
                    Debug.LogError($"{file.name} — {error.Message}", file);
                    return;
                }
            }

            if (!languages.ContainsKey("ru") || !languages.ContainsKey("en"))
            {
                Debug.LogError("Missing ru.json or en.json");
                return;
            }

            var errors = 0;
            foreach (var key in languages.Values.SelectMany(table => table.Keys).Distinct())
            {
                var expected = languages["en"].TryGetValue(key, out var args) ? args : null;
                foreach (var pair in languages)
                    if (!pair.Value.TryGetValue(key, out var actual) || actual != expected)
                    {
                        Debug.LogError($"Missing key or inconsistent parameters — {pair.Key}/{key}");
                        errors++;
                    }
            }
            Debug.Log($"Checked {languages.Count} languages, {errors} errors.");
        }

        [MenuItem("Tools/Localization/Find Unlocalized Text")]
        private static void FindLabels()
        {
            var count = 0;
            void Scan(GameObject root)
            {
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!Regex.IsMatch(label.text ?? "", "[а-яА-ЯёЁa-zA-Z]")) continue;
                    var binding = label.GetComponent<UI.LocalizedText>();
                    if (binding != null && !string.IsNullOrEmpty(new SerializedObject(binding).FindProperty("key").stringValue))
                        continue;
                    if (label.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
                    Debug.LogWarning($"Check dynamic or untranslated text — {label.name}: {label.text}", label);
                    count++;
                }
            }
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                    foreach (var root in scene.GetRootGameObjects()) Scan(root);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" }))
                Scan(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
            Debug.Log($"Found {count} candidates, including runtime placeholders.");
        }
    }
}
