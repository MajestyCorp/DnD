using System.Linq;
using TMPro;
using System.Collections.Generic;
using DnD.Model;
using UnityEngine;

namespace DnD.UI.Spells
{
    public class CharacterSpellsTab : MonoBehaviour
    {
        [SerializeField] private SpellListView listView;
        [SerializeField] private Transform toolbar;
        [SerializeField] private GameObject emptyMessage;
        [SerializeField] private SpellLibraryPopup libraryPopup;
        [SerializeField] private TMP_Dropdown levelFilter;

        private const int AllLevels = -1;
        private readonly List<int> levels = new();
        private List<SpellListEntry> entries = new();
        private int selectedLevel = AllLevels;
        private bool editable;
        private CharacterData character;

        private void Awake()
        {
            LocalizationManager.OnLanguageChanged += RefreshLanguage;
            levelFilter.onValueChanged.AddListener(OnLevelChanged);
            CharacterManager.Instance.OnSetActiveCharacter += OnCharacterChanged;
        }

        private void OnEnable()
        {
            if (CharacterManager.Instance != null)
                OnCharacterChanged(CharacterManager.Instance.ActiveCharacter);
        }

        private void RefreshLanguage()
        {
            if (isActiveAndEnabled) Refresh();
        }

        private void OnDestroy()
        {
            LocalizationManager.OnLanguageChanged -= RefreshLanguage;
            if (levelFilter != null)
                levelFilter.onValueChanged.RemoveListener(OnLevelChanged);
            if (CharacterManager.Instance != null)
                CharacterManager.Instance.OnSetActiveCharacter -= OnCharacterChanged;
        }

        public void SetEditable(bool value)
        {
            editable = value;
            toolbar.gameObject.SetActive(value);
            if (value && selectedLevel != AllLevels)
            {
                selectedLevel = AllLevels;
                levelFilter.SetValueWithoutNotify(0);
                ShowEntries();
            }
            levelFilter.gameObject.SetActive(!value && levels.Count > 1);
            listView.SetEditable(value, Reorder);
        }

        private void Reorder(string id, int index)
        {
            if (!editable || !ReferenceEquals(character, CharacterManager.Instance.ActiveCharacter))
                return;
            CharacterSpellSelection.Move(character, id, index);
            Refresh();
        }

        private void OnCharacterChanged(CharacterData data)
        {
            if (character?.id != data?.id)
                selectedLevel = AllLevels;
            character = data;
            Refresh();
        }

        private void Refresh()
        {
            var catalog = SpellLibrary.Catalog;
            entries = character != null && catalog != null
                ? SpellListEntry.ForCharacter(character, catalog) : new List<SpellListEntry>();

            levels.Clear();
            levels.Add(AllLevels);
            levels.AddRange(entries.Where(e => e.Spell != null)
                .Select(e => e.Spell.level).Distinct().OrderBy(level => level));
            if (!levels.Contains(selectedLevel))
                selectedLevel = AllLevels;

            var labels = new List<string> { LocalizationManager.Get("ui.allLevels") };
            for (var i = 1; i < levels.Count; i++)
                labels.Add(levels[i] == 0 ? LocalizationManager.Get("ui.cantrips") : LocalizationManager.Format("ui.spellLevel", levels[i]));

            levelFilter.ClearOptions();
            levelFilter.AddOptions(labels);
            levelFilter.SetValueWithoutNotify(levels.IndexOf(selectedLevel));
            levelFilter.RefreshShownValue();
            ShowEntries();
            SetEditable(editable);
            emptyMessage.SetActive(character != null && entries.Count == 0);
        }

        private void OnLevelChanged(int index)
        {
            if (editable || index < 0 || index >= levels.Count) return;
            selectedLevel = levels[index];
            ShowEntries();
        }

        private void ShowEntries()
        {
            var visible = selectedLevel == AllLevels
                ? entries : entries.FindAll(entry => entry.Spell?.level == selectedLevel);
            listView.SetItems(visible, Remove);
        }

        public void ButtonAdd()
        {
            if (character != null && SpellLibrary.Catalog != null)
                libraryPopup.Open(character, Refresh);
        }

        private void Remove(SpellListEntry entry)
        {
            if (ReferenceEquals(character, CharacterManager.Instance.ActiveCharacter)
                && CharacterSpellSelection.Remove(character, entry.Id)) Refresh();
        }
    }
}
