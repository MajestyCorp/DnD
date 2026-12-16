using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace DnD
{
    public sealed class LocalizationManager : MonoBehaviour, IInitializer
    {
        private const string Preference = "Language";
        public static LocalizationManager Instance { get; private set; }
        public static event Action OnLanguageChanged;
        public static string Language => Instance != null ? Instance.language : "ru";

        private readonly Dictionary<string, Dictionary<string, string>> dictionaries = new();
        private readonly HashSet<string> missing = new();
        private readonly List<string> lookupOrder = new();
        private readonly HashSet<string> invalidFormats = new();
        private string language;
        public IEnumerable<string> AvailableLanguages => dictionaries.Keys;

        public string NativeName(string code) => Lookup(code, "language.name") ?? code;

        public void InitializeSelf()
        {
            Instance = this;
            dictionaries.Clear();
            foreach (var asset in Resources.LoadAll<TextAsset>("Localization"))
            {
                try
                {
                    var entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(asset.text);
                    if (entries != null && entries.Count > 0) dictionaries[asset.name] = entries;
                }
                catch (JsonException ex)
                {
                    Debug.LogError($"Invalid localization {asset.name}: {ex.Message}");
                }
            }

            var existing = PlayerPrefs.HasKey("ActiveCharacterId") ||
                Directory.Exists(Path.Combine(Application.persistentDataPath, "characters"));
            var initial = existing || Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
            var saved = PlayerPrefs.GetString(Preference, initial);
            SelectLanguage(saved);
            if (lookupOrder.Count == 0)
            {
                Debug.LogError("No localization dictionaries available.");
                return;
            }

            if (!PlayerPrefs.HasKey(Preference)) SaveLanguage();
        }

        private void SelectLanguage(string preferred)
        {
            lookupOrder.Clear();
            void Include(string code)
            {
                if (dictionaries.ContainsKey(code) && !lookupOrder.Contains(code))
                    lookupOrder.Add(code);
            }

            Include(preferred);
            Include("en");
            Include("ru");
            foreach (var code in dictionaries.Keys) Include(code);
            // Keep a valid language code for the independent spell catalog.
            language = lookupOrder.Count > 0 ? lookupOrder[0] : "en";
        }

        public void InitializeAfter() => OnLanguageChanged?.Invoke();

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            OnLanguageChanged = null;
        }

        private void SaveLanguage()
        {
            PlayerPrefs.SetString(Preference, language);
            PlayerPrefs.Save();
        }

        public void SetLanguage(string code)
        {
            if (language == code || !dictionaries.ContainsKey(code)) return;
            SelectLanguage(code);
            SaveLanguage();
            OnLanguageChanged?.Invoke();
        }

        private string Lookup(string code, string key)
        {
            return dictionaries.TryGetValue(code, out var table) && table.TryGetValue(key, out var text)
                && !string.IsNullOrWhiteSpace(text) ? text : null;
        }

        private string Resolve(string key, string fallback, object[] args = null)
        {
            foreach (var code in lookupOrder)
            {
                var text = Lookup(code, key);
                if (text == null)
                {
#if UNITY_EDITOR
                    if (code == language && missing.Add(code + "/" + key))
                        Debug.LogWarning($"Missing translation {code}/{key}");
#endif
                    continue;
                }

                if (args == null) return text;
                try
                {
                    return string.Format(text, args);
                }
                catch (FormatException ex)
                {
                    if (invalidFormats.Add(code + "/" + key))
                        Debug.LogError($"Invalid translation format {code}/{key}: {ex.Message}");
                }
            }
            return fallback ?? "[" + key + "]";
        }

        public static string Get(string key) =>
            Instance != null ? Instance.Resolve(key, null) : "[" + key + "]";

        public static string Format(string key, params object[] args) =>
            Instance != null ? Instance.Resolve(key, null, args ?? Array.Empty<object>()) : "[" + key + "]";

        public static string Option(string id, string fallback) =>
            Instance != null ? Instance.Resolve("option." + id, fallback) : fallback;
    }
}
