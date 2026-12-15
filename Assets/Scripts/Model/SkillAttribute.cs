using Newtonsoft.Json;
using System;

namespace DnD.Model
{
    public enum ESkillProficiency { None = 0, Proficient = 1, Expertise = 2 }

    [Serializable]
    public class SkillAttribute
    {
        public int baseValue;
        public int modifier;
        [JsonIgnore] public ESkillProficiency proficiency;
        [JsonIgnore] public int ProficiencyMultiplier => (int)proficiency;

        // Keep the original JSON format regardless of property order.
        [JsonProperty("master")]
        private bool Master
        {
            get => proficiency != ESkillProficiency.None;
            set
            {
                if (proficiency != ESkillProficiency.Expertise)
                    proficiency = value ? ESkillProficiency.Proficient : ESkillProficiency.None;
            }
        }

        [JsonProperty("expertise")]
        private bool Expertise
        {
            get => proficiency == ESkillProficiency.Expertise;
            set { if (value) proficiency = ESkillProficiency.Expertise; }
        }

        public SkillAttribute(int baseValue = 0, int modifier = 0, bool master = false)
        {
            this.baseValue = baseValue;
            this.modifier = modifier;
            Master = master;
        }

        public void Invalidate(AttributeValue attribute, int masteryBonus)
        {
            baseValue = CalculateValue(attribute, masteryBonus, modifier, proficiency);
        }

        public static int CalculateValue(AttributeValue attribute, int masteryBonus, int modifier, ESkillProficiency proficiency)
        {
            return attribute.TotalModifier + modifier + (int)proficiency * masteryBonus;
        }

        public override string ToString()
        {
            return baseValue >= 0 ?
                "+" + baseValue :
                baseValue.ToString();
        }
    }
}
