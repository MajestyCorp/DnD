using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DnD.UI
{
    public sealed class SettingsPopup : Frame
    {
        [SerializeField] private TMP_Dropdown languageDropdown;
        [SerializeField] private TMP_Text versionText;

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
            versionText.text = "v" + Application.version;
        }

        protected override void OnShowAction()
        {
            base.OnShowAction();
            languageDropdown.SetValueWithoutNotify(Mathf.Max(0, codes.IndexOf(LocalizationManager.Language)));
            languageDropdown.RefreshShownValue();
        }

        private void ChangeLanguage(int index)
        {
            if (index >= 0 && index < codes.Count)
                LocalizationManager.Instance.SetLanguage(codes[index]);
        }
    }
}
