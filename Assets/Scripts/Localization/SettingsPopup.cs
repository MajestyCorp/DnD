using System.Collections.Generic;
using DnD.Profiles;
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

        [SerializeField] private Toggle sourceTogglePrefab;
        [SerializeField] private Transform sourceContent;
        [SerializeField] private CharacterOptionsProfile optionsProfile;

        private readonly Dictionary<ESource, Toggle> sourceToggles = new();
        private readonly HashSet<ESource> available = new() { ESource.PHB };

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
            BuildSources();
        }

        private void BuildSources()
        {
            void Include(ESource[] books)
            {
                if (books != null) available.UnionWith(books);
            }

            var data = SpellLibrary.Catalog?.Data;
            if (data != null)
            {
                foreach (var spell in data.spells) Include(spell.sources);
                foreach (var option in data.classes) Include(option.sources);
                foreach (var list in data.additionalClassLists) Include(list.sources);
                foreach (var subclass in data.subclassLists) Include(subclass.sources);
            }
            if (optionsProfile != null)
            {
                foreach (var race in optionsProfile.Races) Include(race?.sources);
                foreach (var option in optionsProfile.Classes) Include(option?.sources);
            }

            foreach (ESource book in System.Enum.GetValues(typeof(ESource)))
            {
                var toggle = Instantiate(sourceTogglePrefab, sourceContent);
                toggle.name = book.ToString();
                if (book == ESource.PHB)
                    toggle.graphic.color = new Color32(245, 196, 92, 255);
                toggle.interactable = book != ESource.PHB && available.Contains(book);
                toggle.onValueChanged.AddListener(value => SourceManager.Instance.SetEnabled(book, value));
                sourceToggles.Add(book, toggle);
            }
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshSources;
            SourceManager.Changed += RefreshSources;
            RefreshSources();
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshSources;
            SourceManager.Changed -= RefreshSources;
        }

        private void RefreshSources()
        {
            foreach (var pair in sourceToggles)
            {
                var book = pair.Key;
                var toggle = pair.Value;
                toggle.SetIsOnWithoutNotify(SourceManager.IsEnabled(book));
                var label = toggle.GetComponentInChildren<TMP_Text>(true);
                label.text = LocalizationManager.Get("source." + book) + " (" + book + ")";
                if (!available.Contains(book))
                    label.alpha = .6f;
            }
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
