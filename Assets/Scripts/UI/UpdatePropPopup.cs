using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using DnD.Model;

namespace DnD.UI
{
    public enum EUpdatePropMode { Attribute = 0, CurrentStat = 1, MaxStat = 2, IntValue = 3, ThrowAttribute = 4, SkillAttribute = 5, MasteryBonus = 6, Level = 7 }
    public class UpdatePropPopup : Frame
    {
        protected static UpdatePropPopup Instance { get; private set; }

        [SerializeField]
        private TMP_Text titleText;

        [SerializeField, Header("Current Value")]
        private TMP_Text currentLabelText;
        [SerializeField]
        private Transform currentValuePanel;
        [SerializeField]
        private TMP_InputField currentValueInput;

        [SerializeField, Header("Max Value")]
        private CanvasGroup maxValuePanel;
        [SerializeField]
        private TMP_InputField maxValueInput;

        [SerializeField, Header("Modificator Value")]
        private Transform modificatorValuePanel;
        [SerializeField]
        private Toggle modificatorToggle;
        [SerializeField]
        private TMP_InputField modificatorValueInput;
        [SerializeField]
        private Button decModificatorButton;
        [SerializeField]
        private Button incModificatorButton;

        [SerializeField, Header("Modifier Value")]
        private Transform modifierValuePanel;
        [SerializeField]
        private TMP_InputField modifierValueInput;
        [SerializeField]
        private Button decModifierButton;
        [SerializeField]
        private Button incModifierButton;

        [SerializeField, Header("Master Toggle")]
        private Transform masterTogglePanel;
        [SerializeField]
        private Toggle masterToggle;
        [SerializeField, Header("Skill proficiency")]
        private Transform proficiencyPanel;
        [SerializeField] private Toggle proficiencyToggle;
        [SerializeField] private TMP_Text proficiencyLabel;
        [SerializeField] private Transform expertisePanel;
        [SerializeField] private Toggle expertiseToggle;

        private ESkillProficiency SelectedProficiency => expertiseToggle.isOn
            ? ESkillProficiency.Expertise
            : proficiencyToggle.isOn ? ESkillProficiency.Proficient : ESkillProficiency.None;

        protected override void Awake()
        {
            base.Awake();
            proficiencyToggle.onValueChanged.AddListener(value =>
            {
                if (!value) expertiseToggle.SetIsOnWithoutNotify(false);
                OnMasterToggleChanged(value);
            });
            expertiseToggle.onValueChanged.AddListener(value =>
            {
                if (value) proficiencyToggle.SetIsOnWithoutNotify(true);
                OnMasterToggleChanged(value);
            });
        }

        [SerializeField, Header("Read Only Value")]
        private Transform readOnlyValuePanel;
        [SerializeField]
        private TMP_InputField readOnlyValueInput;

        [SerializeField, Header("Temporary hit points")]
        private Transform temporaryPanel;
        [SerializeField] private TMP_InputField temporaryInput;

        [SerializeField, Header("Add Value")]
        private Transform addValuePanel;
        [SerializeField]
        private TMP_InputField addValueInput;

        [SerializeField, Header("Reduce Value")]
        private Transform reduceValuePanel;
        [SerializeField]
        private TMP_InputField reduceValueInput;

        [SerializeField, Header("Buttons")]
        private Button addButton;
        [SerializeField]
        private Button changeButton;

        private bool addBehaviour = false;
        private string title;
        private AttributeValue attributeValue;
        private StatValue statValue;
        private int intValue;
        private int? intIncValue = null;
        private ThrowAttribute throwAttribute;
        private SkillDefinition skill;
        private CharacterData character;
        private SkillAttribute SkillValue => character.skills[skill];
        private EUpdatePropMode propMode;

        private Action callback;
        private Action<int, int?> intCallback;

        public static void PopupLevel(CharacterData character, Action callback)
        {
            var instance = GetInstance();
            instance.addBehaviour = false;
            instance.title = LocalizationManager.Get("ui.levelAcc");
            instance.propMode = EUpdatePropMode.Level;
            instance.character = character;
            instance.callback = callback;
            instance.Init();
        }

        public static void PopupMasteryBonus(CharacterData character, Action callback)
        {
            var instance = GetInstance();
            instance.addBehaviour = false;
            instance.title = LocalizationManager.Get("ui.profAcc");
            instance.propMode = EUpdatePropMode.MasteryBonus;
            instance.character = character;
            instance.callback = callback;
            instance.Init();
        }

        public static void Popup(SkillDefinition skill, CharacterData character, Action callback)
        {
            var instance = GetInstance();

            instance.addBehaviour = false;
            instance.title = skill.DisplayName;
            instance.propMode = EUpdatePropMode.SkillAttribute;
            instance.skill = skill;
            instance.character = character;
            instance.callback = callback;
            instance.Init();
        }

        public static void Popup(string title, ThrowAttribute attribute, int masteryBonus, Action callback)
        {
            var instance = GetInstance();

            instance.addBehaviour = false;
            instance.title = title;
            instance.propMode = EUpdatePropMode.ThrowAttribute;
            instance.throwAttribute = attribute;
            instance.intValue = masteryBonus;
            instance.callback = callback;
            instance.Init();
        }

        public static void Popup(string title, AttributeValue attribute, Action callback)
        {
            var instance = GetInstance();

            instance.addBehaviour = false;
            instance.title = title;
            instance.propMode = EUpdatePropMode.Attribute;
            instance.attributeValue = attribute;
            instance.callback = callback;
            instance.Init();
        }

        public static void Popup(string title, StatValue attribute, EUpdatePropMode mode, Action callback)
        {
            var instance = GetInstance();

            instance.addBehaviour = false;
            instance.title = title;
            instance.propMode = mode;
            instance.statValue = attribute;
            instance.callback = callback;
            instance.Init();
        }

        public static void Popup(string title, int attribute, bool addBehaviour, Action<int, int?> callback, int? attributeInc = null)
        {
            var instance = GetInstance();

            instance.addBehaviour = addBehaviour;
            instance.title = title;
            instance.propMode = EUpdatePropMode.IntValue;
            instance.intValue = attribute;
            instance.intIncValue = attributeInc;
            instance.intCallback = callback;
            instance.Init();
        }

        private static UpdatePropPopup GetInstance()
        {
            if (Instance == null)
            {
                Instance = UnityEngine.Object.FindFirstObjectByType<UpdatePropPopup>(FindObjectsInactive.Include);
            }

            return Instance;
        }

        private void Init()
        {
            titleText.text = LocalizationManager.Format(addBehaviour ? "ui.addFormat" : "ui.editFormat", title);

            InvalidateItems(propMode);
            InvalidateValues(propMode);
            OnModifierValueChange(modifierValueInput.text);

            this.Show();
        }

        private void InvalidateItems(EUpdatePropMode mode)
        {
            var modifierLabel = modifierValuePanel.Find("Label")?.GetComponent<TMP_Text>();
            if (modifierLabel != null)
                modifierLabel.text = mode == EUpdatePropMode.Attribute ? LocalizationManager.Get("ui.bonus") : LocalizationManager.Get("ui.modifier");

            var resultLabel = readOnlyValuePanel.Find("Label")?.GetComponent<TMP_Text>();
            if (resultLabel != null)
                resultLabel.text = mode switch
                {
                    EUpdatePropMode.MasteryBonus => LocalizationManager.Format("ui.total", character.StandardMasteryBonus),
                    EUpdatePropMode.Level => LocalizationManager.Get("ui.xpAfter"),
                    _ => LocalizationManager.Get("ui.current")
                };

            currentLabelText.text = mode == EUpdatePropMode.Level ? LocalizationManager.Get("ui.level") : LocalizationManager.Get("ui.current");
            changeButton.interactable = true;

            currentValuePanel.gameObject.SetActive(
                mode == EUpdatePropMode.Level ||
                mode == EUpdatePropMode.Attribute ||
                mode == EUpdatePropMode.CurrentStat ||
                (mode == EUpdatePropMode.IntValue && !addBehaviour)
            );

            maxValuePanel.gameObject.SetActive(mode == EUpdatePropMode.MaxStat || mode == EUpdatePropMode.CurrentStat);
            maxValuePanel.interactable = mode == EUpdatePropMode.MaxStat;

            modificatorValuePanel.gameObject.SetActive(mode == EUpdatePropMode.Attribute);

            addButton.gameObject.SetActive(false);
            changeButton.gameObject.SetActive(
                mode == EUpdatePropMode.Level ||
                mode == EUpdatePropMode.Attribute ||
                mode == EUpdatePropMode.CurrentStat ||
                mode == EUpdatePropMode.MaxStat ||
                (mode == EUpdatePropMode.IntValue && !addBehaviour) ||
                mode == EUpdatePropMode.ThrowAttribute ||
                mode == EUpdatePropMode.MasteryBonus ||
                mode == EUpdatePropMode.SkillAttribute
            );

            readOnlyValuePanel.gameObject.SetActive(
                mode == EUpdatePropMode.Level ||
                (mode == EUpdatePropMode.IntValue && addBehaviour) ||
                mode == EUpdatePropMode.ThrowAttribute ||
                mode == EUpdatePropMode.MasteryBonus ||
                mode == EUpdatePropMode.SkillAttribute
            );
            modifierValuePanel.gameObject.SetActive(
                mode == EUpdatePropMode.Attribute ||
                mode == EUpdatePropMode.ThrowAttribute ||
                mode == EUpdatePropMode.MasteryBonus ||
                mode == EUpdatePropMode.SkillAttribute ||
                (mode == EUpdatePropMode.IntValue && intIncValue != null)
            );
            masterTogglePanel.gameObject.SetActive(mode == EUpdatePropMode.ThrowAttribute);
            proficiencyPanel.gameObject.SetActive(mode == EUpdatePropMode.SkillAttribute);
            expertisePanel.gameObject.SetActive(mode == EUpdatePropMode.SkillAttribute);
            temporaryPanel.gameObject.SetActive(mode == EUpdatePropMode.CurrentStat);
            addValuePanel.gameObject.SetActive(
                mode == EUpdatePropMode.CurrentStat ||
                (mode == EUpdatePropMode.IntValue && addBehaviour)
            );
            reduceValuePanel.gameObject.SetActive(
                mode == EUpdatePropMode.CurrentStat ||
                (mode == EUpdatePropMode.IntValue && addBehaviour)
            );
        }

        private void InvalidateValues(EUpdatePropMode mode)
        {
            switch (mode)
            {
                case EUpdatePropMode.Attribute:
                    SetCurrentValue(attributeValue.baseValue);
                    SetModificatorValue(attributeValue.modifier);
                    InvalidateModificatorPanel(attributeValue.auto);
                    modificatorToggle.SetIsOnWithoutNotify(attributeValue.auto);
                    SetInputValue(modifierValueInput, attributeValue.bonus);
                    break;
                case EUpdatePropMode.CurrentStat:
                case EUpdatePropMode.MaxStat:
                    SetCurrentValue(statValue.current);
                    SetMaxValue(statValue.max);
                    temporaryInput.SetTextWithoutNotify(statValue.temporary.ToString());
                    if (mode == EUpdatePropMode.CurrentStat)
                        ValidateHitPoints(out _, out _);
                    SetInputValue(addValueInput, 0);
                    SetInputValue(reduceValueInput, 0);
                    break;
                case EUpdatePropMode.Level:
                    SetCurrentValue(character.level, true);
                    UpdateLevelPreview();
                    break;
                case EUpdatePropMode.IntValue:
                    SetCurrentValue(intValue);
                    SetInputValue(readOnlyValueInput, intValue);
                    SetInputValue(addValueInput, 0);
                    SetInputValue(reduceValueInput, 0);

                    if(intIncValue != null)
                    {
                        SetInputValue(modifierValueInput, intIncValue.Value);
                    }

                    break;
                case EUpdatePropMode.ThrowAttribute:
                    SetInputValue(readOnlyValueInput, throwAttribute.baseValue);
                    SetInputValue(modifierValueInput, throwAttribute.modifier);
                    SetToggle(masterToggle, throwAttribute.master);
                    break;
                case EUpdatePropMode.SkillAttribute:
                    var skillAttribute = SkillValue;
                    proficiencyLabel.text = LocalizationManager.Format("ui.skillProf", skill.AbilityName);
                    proficiencyToggle.SetIsOnWithoutNotify(skillAttribute.ProficiencyMultiplier > 0);
                    expertiseToggle.SetIsOnWithoutNotify(skillAttribute.proficiency == ESkillProficiency.Expertise);
                    SetInputValue(modifierValueInput, skillAttribute.modifier);
                    break;
                case EUpdatePropMode.MasteryBonus:
                    SetInputValue(modifierValueInput, character.MasteryBonusAdjustment);
                    break;
            }
        }
        #region CurrentValue
        private int GetCurrentValue()
        {
            var value = currentValueInput.text;
            return int.TryParse(value, out var number) ? number : 0;
        }

        private void SetCurrentValue(int value, bool withoutNotify = false)
        {
            if (withoutNotify)
                currentValueInput.SetTextWithoutNotify(value.ToString());
            else
                currentValueInput.text = value.ToString();
        }

        private bool CanIncCurrentValue(int value)
        {
            return propMode switch
            {
                EUpdatePropMode.Level => value < CharacterData.MaxLevel,
                EUpdatePropMode.CurrentStat => value < statValue.max,
                _ => true,
            };
        }

        public void ButtonDecCurrentValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetCurrentValue();
            if (propMode != EUpdatePropMode.Level || value > 1)
                SetCurrentValue(--value);
        }

        public void ButtonIncCurrentValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetCurrentValue();
            if (CanIncCurrentValue(value))
                SetCurrentValue(++value);
        }
        #endregion
        #region MaxValue
        private int GetMaxValue()
        {
            var value = maxValueInput.text;
            return int.TryParse(value, out var number) ? number : 0;
        }

        private void SetMaxValue(int value)
        {
            maxValueInput.SetTextWithoutNotify(value.ToString());
        }

        public void ButtonDecMaxValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetMaxValue();
            if (value > 0)
                SetMaxValue(--value);
        }

        public void ButtonIncMaxValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetMaxValue();
            SetMaxValue(++value);
        }
        #endregion
        #region ModificatorValue
        private int GetModificatorValue()
        {
            var value = modificatorValueInput.text;
            return int.TryParse(value, out var number) ? number : 0;
        }

        private void SetModificatorValue(int value)
        {
            modificatorValueInput.text = value >= 0 ? "+" + value.ToString() : value.ToString();
        }

        public void ButtonDecTemporary() => ChangeTemporary(-1);
        public void ButtonIncTemporary() => ChangeTemporary(1);
        public void ButtonClearTemporary() => ChangeTemporary(0);

        private void ChangeTemporary(int delta)
        {
            SoundManager.Instance.PlayClick();
            var value = GetInputValue(temporaryInput);
            temporaryInput.text = delta == 0 ? "0" :
                Math.Max(0L, Math.Min(int.MaxValue, (long)value + delta)).ToString();
        }

        private bool ValidateHitPoints(out int current, out int temporary)
        {
            var currentValid = int.TryParse(currentValueInput.text, out current);
            var temporaryValid = int.TryParse(temporaryInput.text, out temporary)
                || string.IsNullOrWhiteSpace(temporaryInput.text);

            changeButton.interactable = currentValid && temporaryValid;
            titleText.text = !currentValid ? LocalizationManager.Get("ui.checkHP")
                : !temporaryValid ? LocalizationManager.Get("ui.checkTemp")
                : LocalizationManager.Format("ui.editFormat", title);
            return currentValid && temporaryValid;
        }

        private bool TryApplyHitPointInputs()
        {
            if (!ValidateHitPoints(out var current, out var temporary))
                return false;

            statValue.current = Mathf.Min(current, statValue.max);
            statValue.SetTemporary(temporary);
            return true;
        }

        public void OnTemporaryChanged(string text)
        {
            if (propMode != EUpdatePropMode.CurrentStat) return;
            if (int.TryParse(text, out var value) && value < 0)
                temporaryInput.SetTextWithoutNotify("0");
            ValidateHitPoints(out _, out _);
        }

        public void ButtonAddValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetInputValue(addValueInput);

            if (value == 0)
                return;

            switch (propMode)
            {
                case EUpdatePropMode.CurrentStat:
                    if (value < 0 || !TryApplyHitPointInputs()) return;
                    statValue.Heal(value);
                    callback.Invoke();
                    break;
                case EUpdatePropMode.IntValue:
                    intCallback?.Invoke(intValue + value, intIncValue != null ? GetInputValue(modifierValueInput) : null);
                    break;
            }

            Hide();
        }

        public void ButtonReduceValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetInputValue(reduceValueInput);

            if (value == 0)
                return;

            switch (propMode)
            {
                case EUpdatePropMode.CurrentStat:
                    if (value < 0 || !TryApplyHitPointInputs()) return;
                    statValue.ApplyDamage(value);
                    callback.Invoke();
                    break;
                case EUpdatePropMode.IntValue:
                    intCallback?.Invoke(Mathf.Max(intValue - value, 0), intIncValue != null ? GetInputValue(modifierValueInput) : null);
                    break;
            }

            Hide();
        }

        private void SetInputValue(TMP_InputField input, int value)
        {
            input.text = value.ToString();
        }

        private void SetToggle(Toggle toggle, bool value)
        {
            toggle.SetIsOnWithoutNotify(value);
        }

        private int GetInputValue(TMP_InputField input)
        {
            var value = input.text;
            return int.TryParse(value, out var number) ? number : 0;
        }

        public void ButtonDecModificatorValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetModificatorValue();
            SetModificatorValue(--value);
        }

        public void ButtonIncModificatorValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetModificatorValue();
            SetModificatorValue(++value);
        }

        public void ButtonDecModifierValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetInputValue(modifierValueInput);
            SetInputValue(modifierValueInput, --value);

            OnModifierValueChange(modifierValueInput.text);
        }

        public void ButtonIncModifierValue()
        {
            SoundManager.Instance.PlayClick();
            var value = GetInputValue(modifierValueInput);
            SetInputValue(modifierValueInput, ++value);

            OnModifierValueChange(modifierValueInput.text);
        }
        #endregion

        public void ButtonChange()
        {
            SoundManager.Instance.PlayClick();
            switch (propMode)
            {
                case EUpdatePropMode.Attribute:
                    attributeValue.baseValue = GetCurrentValue();
                    attributeValue.modifier = GetModificatorValue();
                    attributeValue.auto = modificatorToggle.isOn;
                    attributeValue.bonus = GetInputValue(modifierValueInput);
                    callback.Invoke();
                    break;
                case EUpdatePropMode.CurrentStat:
                    if (!TryApplyHitPointInputs()) return;
                    callback.Invoke();
                    break;
                case EUpdatePropMode.MaxStat:
                    statValue.SetMaxValue(GetMaxValue());
                    callback.Invoke();
                    break;
                case EUpdatePropMode.IntValue:
                    intCallback?.Invoke(GetCurrentValue(), intIncValue != null ? GetInputValue(modifierValueInput) : null);
                    break;
                case EUpdatePropMode.ThrowAttribute:
                    throwAttribute.baseValue = GetInputValue(readOnlyValueInput);
                    throwAttribute.modifier = GetInputValue(modifierValueInput);
                    throwAttribute.master = masterToggle.isOn;
                    callback.Invoke();
                    break;
                case EUpdatePropMode.SkillAttribute:
                    SkillValue.modifier = GetInputValue(modifierValueInput);
                    SkillValue.proficiency = SelectedProficiency;
                    callback.Invoke();
                    break;
                case EUpdatePropMode.Level:
                    if (!UpdateLevelPreview()) return;
                    character.experience = character.GetExperienceForLevel(GetCurrentValue());
                    callback.Invoke();
                    break;
                case EUpdatePropMode.MasteryBonus:
                    character.SetMasteryBonusAdjustment(GetInputValue(modifierValueInput));
                    callback.Invoke();
                    break;
            }
            Hide();
        }

        private bool UpdateLevelPreview()
        {
            var level = GetCurrentValue();
            var valid = level >= 1 && level <= CharacterData.MaxLevel;
            changeButton.interactable = valid;
            readOnlyValueInput.SetTextWithoutNotify(valid
                ? character.GetExperienceForLevel(level).ToString()
                : string.Empty);
            return valid;
        }

        public void OnCurrentValueChange(string text)
        {
            var value = GetCurrentValue();
            switch (propMode)
            {
                case EUpdatePropMode.Level:
                    UpdateLevelPreview();
                    break;
                case EUpdatePropMode.CurrentStat:
                    if (value > statValue.max)
                        SetCurrentValue(statValue.max, true);
                    ValidateHitPoints(out _, out _);
                    break;
                case EUpdatePropMode.Attribute:
                    if (modificatorToggle.isOn)
                    {
                        var modifier = Mathf.FloorToInt((value - 10) / 2f);
                        SetModificatorValue(modifier);
                    }
                    break;
            }

        }

        public void OnModifierValueChange(string text)
        {
            var modifier = GetInputValue(modifierValueInput);
            int points;
            switch (propMode)
            {
                case EUpdatePropMode.SkillAttribute:
                    points = SkillAttribute.CalculateValue(skill.Resolve(character).Value,
                        character.masteryBonus, modifier, SelectedProficiency);
                    break;
                case EUpdatePropMode.MasteryBonus:
                    points = character.StandardMasteryBonus + modifier;
                    break;
                case EUpdatePropMode.ThrowAttribute:
                    var delta = (masterToggle.isOn ? 1 : 0) - (throwAttribute.master ? 1 : 0);
                    points = throwAttribute.GetOriginalValue() + modifier + delta * intValue;
                    break;
                default:
                    return;
            }
            SetInputValue(readOnlyValueInput, points);
        }

        public void OnModificatorToggleChanged(bool value)
        {
            SoundManager.Instance.PlayClick();
            InvalidateModificatorPanel(value);
            OnCurrentValueChange("");
        }

        public void OnMasterToggleChanged(bool value)
        {
            SoundManager.Instance.PlayClick();
            OnModifierValueChange(modifierValueInput.text);
        }

        private void InvalidateModificatorPanel(bool autoCalc)
        {
            modificatorValueInput.interactable = decModificatorButton.interactable = incModificatorButton.interactable = !autoCalc;
        }
    }
}
