using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    [RequireComponent(typeof(RectTransform)), DisallowMultipleComponent]
    public sealed class ScalableRowHeight : MonoBehaviour
    {
        // A cloned skill row may already have the current scale applied.
        [SerializeField, HideInInspector] private float originalHeight;
        [SerializeField, Min(0)] private float extraHeightAtDoubleSize;

        private void OnEnable()
        {
            if (originalHeight == 0)
                originalHeight = ((RectTransform)transform).sizeDelta.y;

            TextScaleManager.OnTextScaleChanged += Apply;
            Apply();
        }

        private void OnDisable() => TextScaleManager.OnTextScaleChanged -= Apply;

        private void Apply()
        {
            var manager = TextScaleManager.Instance;
            if (manager == null) return;

            var rect = (RectTransform)transform;
            float growth = Mathf.Max(0, manager.Percent - TextScaleManager.DefaultPercent) / 100f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                originalHeight + extraHeightAtDoubleSize * growth);
            LayoutRebuilder.MarkLayoutForRebuild(rect);
        }
    }
}
