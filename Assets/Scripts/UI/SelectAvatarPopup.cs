using System;
using System.Linq;
using DnD.Profiles;

namespace DnD.UI
{
    public sealed class SelectAvatarPopup : SelectIconPopup
    {
        protected override ImageLibrary Library => CustomAvatarManager.Instance.Portraits;

        public override void InitializeSelf() => InitializeTemplate();

        public void OpenPortraits(ItemIconsProfile profile, Action<int, int, string> callback)
            => Open(profile, callback);

        protected override string DeleteMessage(string id)
        {
            int count = CharacterManager.Instance.GetCharacters().Count(hero => hero.customAvatarId == id);
            return count == 0 ? LocalizationManager.Get("avatar.delete")
                : LocalizationManager.Format("avatar.deleteUsed", count);
        }
    }
}
