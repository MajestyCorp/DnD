using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI.Tabs
{
    // The parent layout reads the tab height before the nested ContentSizeFitter updates it.
    [DisallowMultipleComponent]
    public sealed class TabScrollLayout : MonoBehaviour
    {
        private bool pending;

        private void OnEnable() => pending = true;
        private void OnRectTransformDimensionsChange() => pending = true;

        private void LateUpdate()
        {
            if (!pending) return;
            pending = false;
            if (transform.parent is RectTransform content)
                LayoutRebuilder.MarkLayoutForRebuild(content);
        }
    }
}
