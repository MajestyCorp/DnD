using DnD.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI.Tabs
{
    public class TitleItemUI : TabItemUI, ILayoutElement
    {
        [SerializeField]
        private TextMeshProUGUI titleText;

        private TitleContent data;

        // The parent layout assigns the width before asking for the wrapped title height.
        public float preferredHeight => Mathf.Max(layoutElement.preferredHeight, titleText.preferredHeight + 12f);
        public float minHeight => -1;
        public float minWidth => -1;
        public float preferredWidth => -1;
        public float flexibleWidth => -1;
        public float flexibleHeight => -1;
        public int layoutPriority => 2;
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }

        private void OnEnable() => TextScaleManager.OnTextScaleChanged += MarkLayout;
        private void OnDisable() => TextScaleManager.OnTextScaleChanged -= MarkLayout;
        private void MarkLayout() => LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);

        public override EContentType GetContentType()
        {
            return EContentType.Title;
        }

        public override void Initialize(CharacterTabContent tab, DnD.Model.TabContent item)
        {
            base.Initialize(tab, item);
            data = item as TitleContent;
            Invalidate();
            gameObject.SetActive(true);
        }

        protected override void Invalidate()
        {
            name = data.title;
            titleText.text = data.title;
            MarkLayout();
        }
    }
}