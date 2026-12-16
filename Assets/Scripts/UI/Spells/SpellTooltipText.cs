using System.Collections.Generic;
using DnD.Model.Spells;

namespace DnD.UI.Spells
{
    public static class SpellTooltipText
    {
        public static string Format(SpellDefinition spell, string language)
        {
            var text = spell.GetText(language);
            var lines = new List<string>
            {
                text.name,
                (spell.level == 0 ? LocalizationManager.Get("ui.cantrip") : LocalizationManager.Format("ui.spellLevel", spell.level)) + " · " + text.school,
                LocalizationManager.Format("ui.time", text.castingTime), LocalizationManager.Format("ui.range", text.range),
                LocalizationManager.Format("ui.components", text.components), LocalizationManager.Format("ui.duration", text.duration)
            };
            if (spell.texts.TryGetValue("en", out var english)
                && !string.IsNullOrWhiteSpace(english?.name)
                && !string.Equals(text.name.Trim(), english.name.Trim(), System.StringComparison.OrdinalIgnoreCase))
                lines.Insert(1, english.name.Trim());

            if (!string.IsNullOrWhiteSpace(text.materials)) lines.Add(LocalizationManager.Format("ui.materials", text.materials));
            if (spell.ritual) lines.Add(LocalizationManager.Get("ui.ritual"));
            if (spell.concentration) lines.Add(LocalizationManager.Get("ui.concentration"));
            lines.Add("");
            lines.Add(text.description);
            return string.Join("\n", lines);
        }
    }
}
