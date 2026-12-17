using DnD.Model;
using DnD.Profiles;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    public class Avatar : MonoBehaviour
    {
        [SerializeField] private bool isCreator = false;
        [SerializeField] private ItemIconsProfile profile;
        [SerializeField] private Image avatarImage;
        [SerializeField] private Button selectButton;
        [SerializeField] private SelectAvatarPopup selectPopup;

        public int CurrentIndex { get; private set; }
        public int CurrentGroup { get; private set; }
        public string CustomId { get; private set; }
        private string acquired;
        private bool editable;
        private CharacterData hero;
        private int selectionVersion;

        private void Awake()
        {
            if (selectButton != null) selectButton.onClick.AddListener(ButtonSelect);
        }

        private void OnEnable()
        {
            CustomAvatarManager.Instance.Portraits.Deleted += OnDeleted;
            RefreshImage();
        }

        private void OnDestroy()
        {
            if (selectButton != null) selectButton.onClick.RemoveListener(ButtonSelect);
        }

        private void OnDisable()
        {
            selectionVersion++;
            if (CustomAvatarManager.Instance != null)
                CustomAvatarManager.Instance.Portraits.Deleted -= OnDeleted;
            Release();
        }

        private void Release()
        {
            if (acquired != null && CustomAvatarManager.Instance != null)
                CustomAvatarManager.Instance.Portraits.Release(acquired);
            acquired = null;
        }

        private void OnDeleted(string id)
        {
            if (CustomId != id) return;
            CustomId = null;
            CurrentGroup = CurrentIndex = -1;
            RefreshImage();
        }

        public void Invalidate(CharacterData data)
        {
            selectionVersion++;
            hero = data;
            CurrentGroup = data?.avatarGroupIndex ?? 0;
            CurrentIndex = data?.avatarIndex ?? 0;
            CustomId = data?.customAvatarId;
            if (isActiveAndEnabled) RefreshImage();
        }

        public void SetEditMode(bool value)
        {
            editable = value;
            if (!value) selectionVersion++;
            if (selectButton != null) selectButton.gameObject.SetActive(value);
        }

        private void RefreshImage()
        {
            Sprite sprite;
            if (string.IsNullOrEmpty(CustomId))
            {
                Release();
                sprite = profile != null ? profile.GetIcon(CurrentGroup, CurrentIndex) : null;
            }
            else
            {
                if (acquired == CustomId && avatarImage.sprite != null) return;
                Release();
                sprite = CustomAvatarManager.Instance.Portraits.Acquire(CustomId);
                if (sprite != null) acquired = CustomId;
            }

            avatarImage.sprite = sprite;
            avatarImage.enabled = sprite != null;
        }

        public void ButtonSelect()
        {
            if (!editable || profile == null || selectPopup == null || (!isCreator && hero == null)) return;
            var version = ++selectionVersion;
            selectPopup.OpenPortraits(profile, (group, index, customId) =>
            {
                if (this == null || !isActiveAndEnabled || !editable || version != selectionVersion
                    || (customId == null && profile.GetIcon(group, index) == null)) return;
                if (!isCreator)
                {
                    if (!ReferenceEquals(hero, CharacterManager.Instance.ActiveCharacter)) return;
                    var previousGroup = hero.avatarGroupIndex;
                    var previousIndex = hero.avatarIndex;
                    var previousCustom = hero.customAvatarId;
                    hero.avatarGroupIndex = group;
                    hero.avatarIndex = index;
                    hero.customAvatarId = customId;
                    if (!hero.Save())
                    {
                        hero.avatarGroupIndex = previousGroup;
                        hero.avatarIndex = previousIndex;
                        hero.customAvatarId = previousCustom;
                        return;
                    }
                }
                CurrentGroup = group;
                CurrentIndex = index;
                CustomId = customId;
                RefreshImage();
            });
        }
    }
}
