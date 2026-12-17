using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    public sealed class SettingsPopup : Frame
    {
        [SerializeField] private TMP_Dropdown languageDropdown;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private Slider scaleSlider;
        [SerializeField] private TMP_Text scaleValue;
        [SerializeField] private Button resetScaleButton;

        private readonly List<string> codes = new();

        protected override void Awake()
        {
            base.Awake();
            languageDropdown.ClearOptions();
            var manager = LocalizationManager.Instance;
            codes.AddRange(manager.AvailableLanguages);
            codes.Sort(System.StringComparer.Ordinal);
            languageDropdown.interactable = codes.Count > 1;
            languageDropdown.AddOptions(codes.Count == 0
                ? new List<string> { "Нет переводов / No translations" }
                : codes.ConvertAll(manager.NativeName));
            languageDropdown.onValueChanged.AddListener(ChangeLanguage);
            scaleSlider.wholeNumbers = true;
            scaleSlider.minValue = TextScaleManager.MinPercent / TextScaleManager.Step;
            scaleSlider.maxValue = TextScaleManager.MaxPercent / TextScaleManager.Step;
            scaleSlider.onValueChanged.AddListener(ChangeScale);
            resetScaleButton.onClick.AddListener(ResetScale);
            versionText.text = "v" + Application.version;
        }

        protected override void OnShowAction()
        {
            base.OnShowAction();
            languageDropdown.SetValueWithoutNotify(Mathf.Max(0, codes.IndexOf(LocalizationManager.Language)));
            languageDropdown.RefreshShownValue();
            RefreshScale();
        }

        protected override void OnHideAction()
        {
            base.OnHideAction();
            PlayerPrefs.Save();
        }

        private void ChangeScale(float step)
        {
            TextScaleManager.Instance.SetPercent(Mathf.RoundToInt(step) * TextScaleManager.Step);
            RefreshScale();
        }

        private void ResetScale()
        {
            TextScaleManager.Instance.SetPercent(TextScaleManager.DefaultPercent);
            RefreshScale();
        }

        private void RefreshScale()
        {
            int percent = TextScaleManager.Instance.Percent;
            scaleSlider.SetValueWithoutNotify(percent / TextScaleManager.Step);
            scaleValue.text = percent + "%";
            resetScaleButton.interactable = percent != TextScaleManager.DefaultPercent;
        }

        private void ChangeLanguage(int index)
        {
            if (index >= 0 && index < codes.Count)
                LocalizationManager.Instance.SetLanguage(codes[index]);
        }
    }
}
