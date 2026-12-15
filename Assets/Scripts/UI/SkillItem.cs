using UnityEngine;
using TMPro;
using DnD.Model;
using UnityEngine.UI;

namespace DnD.UI
{
    public class SkillItem : MonoBehaviour
    {
        [SerializeField]
        private Image border;
        [SerializeField] private Color expertiseColor = new Color32(255, 196, 64, 225);
        [SerializeField] private Color proficientColor = new Color32(68, 211, 139, 210);
        [SerializeField] private Color relatedColor = new Color32(123, 83, 243, 128);
        [SerializeField] private Color defaultColor = new Color32(125, 133, 150, 80);
        [SerializeField]
        private TMP_Text valueText;
        [SerializeField]
        private TMP_Text labelText;
        [SerializeField]
        private Button button;

        private SkillDefinition skill;
        private CharacterData character;

        public void ButtonClick()
        {
            SoundManager.Instance.PlayClick();
            UpdatePropPopup.Popup(skill, character, SaveData);
        }

        public void SetEditable(bool value)
        {
            button.interactable = value;
        }

        private void SaveData()
        {
            character.Recalculate();
            Invalidate(skill, character);
            character.Save();
        }

        public void Invalidate(SkillDefinition skill, CharacterData character)
        {
            this.skill = skill;
            name = skill.DisplayName;
            var attribute = character.skills[skill];
            this.character = character;

            border.gameObject.SetActive(true);
            border.color = attribute.proficiency switch
            {
                ESkillProficiency.Expertise => expertiseColor,
                ESkillProficiency.Proficient => proficientColor,
                _ when skill.Resolve(character).Save.master => relatedColor,
                _ => defaultColor
            };
            valueText.text = attribute.ToString();
            labelText.text = attribute.proficiency == ESkillProficiency.Expertise ? skill.DisplayName + " (x2)" : skill.DisplayName;
            if (!labelText.enableAutoSizing) labelText.fontSizeMax = labelText.fontSize;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = Mathf.Min(labelText.fontSizeMin, 16);
        }
    }
}
