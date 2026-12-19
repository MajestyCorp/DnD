using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DnD.UI
{
    public sealed class AboutPopup : Frame, IPointerClickHandler
    {
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text versionText;

        protected override void OnShowAction()
        {
            base.OnShowAction();
            body.text = LocalizationManager.Get("about.body");
            versionText.text = "CrionGames  ·  v" + Application.version;
            scroll.StopMovement();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 1;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsVisible || eventData.button != PointerEventData.InputButton.Left) return;
            int index = TMP_TextUtilities.FindIntersectingLink(body, eventData.position, eventData.pressEventCamera);
            if (index < 0) return;

            string url = body.textInfo.linkInfo[index].GetLinkID() switch
            {
                "catalog" => "https://github.com/katoquro/DnD_SpellBook_5e",
                "original" => "https://github.com/Etignis/DnD_SpellList_eng_rus",
                "license" => "https://creativecommons.org/licenses/by-nc-sa/3.0/",
                "scpc" => "https://guidetohomebrew.blogspot.com/p/sprouting-chaos-players-companion.html",
                "policy" => "https://company.wizards.com/en/legal/fancontentpolicy",
                _ => null
            };
            if (url != null) Application.OpenURL(url);
        }
    }
}
