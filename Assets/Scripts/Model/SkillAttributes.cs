using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DnD.Model
{
    public enum ESkillType
    {
        Acrobatics, Investigation, Athletics, Perception, Survival, Performance,
        Intimidation, History, SleightOfHand, Arcana, Medicine, Deception,
        Nature, Insight, Religion, Stealth, Persuasion, AnimalHandling
    }

    public enum EAbilityType { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma }

    public sealed class SkillDefinition
    {
        public ESkillType Type { get; }
        public EAbilityType Ability { get; }
        // Keep save keys stable across enum renames and translations.
        public string Key { get; }
        internal string LegacyKey { get; }
        public string DisplayName => LocalizationManager.Get("skill." + Key);

        internal SkillDefinition(ESkillType type, string key, string legacyKey, EAbilityType ability)
        {
            Type = type;
            Key = key;
            LegacyKey = legacyKey;
            Ability = ability;
        }

        public string AbilityName => Ability switch
        {
            EAbilityType.Strength => LocalizationManager.Get("ui.strength"),
            EAbilityType.Dexterity => LocalizationManager.Get("ui.dexterity"),
            EAbilityType.Constitution => LocalizationManager.Get("ui.constitution"),
            EAbilityType.Intelligence => LocalizationManager.Get("ui.intelligence"),
            EAbilityType.Wisdom => LocalizationManager.Get("ui.wisdom"),
            EAbilityType.Charisma => LocalizationManager.Get("ui.charisma"),
            _ => throw new ArgumentOutOfRangeException()
        };

        public (AttributeValue Value, ThrowAttribute Save) Resolve(CharacterData data) => Ability switch
        {
            EAbilityType.Strength => (data.strength, data.throws.strength),
            EAbilityType.Dexterity => (data.dexterity, data.throws.dexterity),
            EAbilityType.Constitution => (data.constitution, data.throws.constitution),
            EAbilityType.Intelligence => (data.intelligence, data.throws.intelligence),
            EAbilityType.Wisdom => (data.wisdom, data.throws.wisdom),
            EAbilityType.Charisma => (data.charisma, data.throws.charisma),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    [Serializable]
    public class SkillAttributes
    {
        public static readonly IReadOnlyList<SkillDefinition> Definitions = Array.AsReadOnly(new[]
        {
            new SkillDefinition(ESkillType.Acrobatics, "Acrobatics", "Акробатика", EAbilityType.Dexterity),
            new SkillDefinition(ESkillType.Investigation, "Investigation", "Анализ", EAbilityType.Intelligence),
            new SkillDefinition(ESkillType.Athletics, "Athletics", "Атлетика", EAbilityType.Strength),
            new SkillDefinition(ESkillType.Perception, "Perception", "Внимательность", EAbilityType.Wisdom),
            new SkillDefinition(ESkillType.Survival, "Survival", "Выживание", EAbilityType.Wisdom),
            new SkillDefinition(ESkillType.Performance, "Performance", "Выступление", EAbilityType.Charisma),
            new SkillDefinition(ESkillType.Intimidation, "Intimidation", "Запугивание", EAbilityType.Charisma),
            new SkillDefinition(ESkillType.History, "History", "История", EAbilityType.Intelligence),
            new SkillDefinition(ESkillType.SleightOfHand, "SleightOfHand", "Ловкость рук", EAbilityType.Dexterity),
            new SkillDefinition(ESkillType.Arcana, "Arcana", "Магия", EAbilityType.Intelligence),
            new SkillDefinition(ESkillType.Medicine, "Medicine", "Медицина", EAbilityType.Wisdom),
            new SkillDefinition(ESkillType.Deception, "Deception", "Обман", EAbilityType.Charisma),
            new SkillDefinition(ESkillType.Nature, "Nature", "Природа", EAbilityType.Intelligence),
            new SkillDefinition(ESkillType.Insight, "Insight", "Проницательность", EAbilityType.Wisdom),
            new SkillDefinition(ESkillType.Religion, "Religion", "Религия", EAbilityType.Intelligence),
            new SkillDefinition(ESkillType.Stealth, "Stealth", "Скрытность", EAbilityType.Dexterity),
            new SkillDefinition(ESkillType.Persuasion, "Persuasion", "Убеждение", EAbilityType.Charisma),
            new SkillDefinition(ESkillType.AnimalHandling, "AnimalHandling", "Уход за животными", EAbilityType.Wisdom),
        });

        [JsonProperty("attributes")]
        private Dictionary<string, SkillAttribute> attributes;

        public SkillAttribute this[SkillDefinition skill] => attributes[skill.Key];

        public SkillAttributes() => Normalize();

        public void Normalize()
        {
            attributes ??= new Dictionary<string, SkillAttribute>();
            foreach (var skill in Definitions)
            {
                // Keep unrecognized entries for export. Prefer the stable key in mixed files.
                attributes.TryGetValue(skill.LegacyKey, out var legacy);
                if (!attributes.TryGetValue(skill.Key, out var value) || value == null)
                    attributes[skill.Key] = legacy ?? new SkillAttribute();
                attributes.Remove(skill.LegacyKey);
            }
        }

        // Before v2 a skill could mirror its saving throw. Keep the player's own modifier.
        public void ClearInheritedProficiency(CharacterData data)
        {
            foreach (var definition in Definitions)
            {
                var skill = this[definition];
                if (skill.proficiency == ESkillProficiency.Proficient && definition.Resolve(data).Save.master)
                    skill.proficiency = ESkillProficiency.None;
            }
        }

        public void Invalidate(CharacterData data)
        {
            foreach (var skill in Definitions)
                this[skill].Invalidate(skill.Resolve(data).Value, data.masteryBonus);
        }
    }
}
