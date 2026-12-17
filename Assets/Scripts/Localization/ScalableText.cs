using TMPro;
using UnityEngine;

namespace DnD.UI
{
    // Capture the limits after LocalizedText has configured auto sizing.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(TMP_Text)), DisallowMultipleComponent]
    public sealed class ScalableText : MonoBehaviour
    {
        [SerializeField, Range(100, TextScaleManager.MaxPercent)]
        private int maxPercent = TextScaleManager.MaxPercent;

        // Instantiating a live row copies its scaled TMP values. Copy the original sizes too.
        [SerializeField, HideInInspector] private float originalSize;
        [SerializeField, HideInInspector] private float originalMin;
        [SerializeField, HideInInspector] private float originalMax;
        private TMP_Text label;

        private void OnEnable()
        {
            label = GetComponent<TMP_Text>();
            // Some prefab instances override the text font with an icon font.
            if (label.font != null && label.font.name.StartsWith("Font Awesome")) return;

            if (originalSize == 0)
            {
                originalSize = label.fontSize;
                originalMin = label.fontSizeMin;
                originalMax = label.fontSizeMax;
            }

            TextScaleManager.OnTextScaleChanged += Apply;
            Apply();
        }

        private void OnDisable() => TextScaleManager.OnTextScaleChanged -= Apply;

        private void Apply()
        {
            var manager = TextScaleManager.Instance;
            if (manager == null) return;
            float scale = Mathf.Min(manager.Percent, maxPercent) / 100f;
            if (label.enableAutoSizing)
            {
                label.fontSizeMin = originalMin * scale;
                label.fontSizeMax = originalMax * scale;
            }
            else
            {
                label.fontSize = originalSize * scale;
            }
        }
    }
}
