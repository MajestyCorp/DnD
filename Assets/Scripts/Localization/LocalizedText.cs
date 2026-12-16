using TMPro;
using UnityEngine;

namespace DnD.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;
        private TMP_Text label;

        private void OnEnable()
        {
            label = GetComponent<TMP_Text>();
            if (!string.IsNullOrEmpty(key) && !label.enableAutoSizing)
            {
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Min(label.fontSize, Mathf.Max(16, label.fontSize * 0.65f));
                label.enableAutoSizing = true;
            }
            LocalizationManager.OnLanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => LocalizationManager.OnLanguageChanged -= Refresh;

        private void Refresh()
        {
            if (LocalizationManager.Instance != null && !string.IsNullOrEmpty(key))
                label.text = LocalizationManager.Get(key);
        }
    }
}
