using DnD.Profiles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    // Keep a reference only while this image is visible. Inventory cells are reused.
    public sealed class ItemIconView : MonoBehaviour
    {
        private Image target;
        private GameObject placeholder;
        private GameObject missingIcon;
        private ImageLibrary library;
        private string id;
        private bool acquired;

        public static void Bind(Image image, ItemIconsProfile profile, int group, int index,
            string customId, GameObject placeholder = null)
        {
            var view = image.GetComponent<ItemIconView>();
            if (view != null)
            {
                view.Release();
                if (view.missingIcon != null) view.missingIcon.SetActive(false);
            }
            if (string.IsNullOrEmpty(customId))
            {
                if (view != null) view.id = null;
                image.sprite = profile.GetIcon(group, index);
                image.enabled = image.sprite != null;
                if (placeholder != null) placeholder.SetActive(image.sprite == null);
                return;
            }

            if (view == null) view = image.gameObject.AddComponent<ItemIconView>();
            view.target = image;
            view.placeholder = placeholder;
            view.id = customId;
            if (view.isActiveAndEnabled) view.Load();
        }

        private void OnEnable()
        {
            if (id != null) Load();
        }

        private void Load()
        {
            library = CustomAvatarManager.Instance.ItemIcons;
            target.sprite = library.Acquire(id);
            acquired = target.sprite != null;
            target.enabled = acquired;
            ShowMissing(!acquired);
            if (acquired) library.Deleted += OnDeleted;
        }

        private void OnDeleted(string deleted)
        {
            if (deleted != id) return;
            Release();
            ShowMissing(true);
        }

        private void ShowMissing(bool missing)
        {
            // Editors already have a placeholder. In cells the marker must move with the icon.
            if (placeholder != null)
            {
                placeholder.SetActive(missing);
                return;
            }

            if (missing && missingIcon == null)
            {
                missingIcon = new GameObject("MissingIcon", typeof(RectTransform));
                missingIcon.layer = gameObject.layer;
                var rect = (RectTransform)missingIcon.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;

                var label = missingIcon.AddComponent<TextMeshProUGUI>();
                label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = 8;
                label.fontSizeMax = 60;
                label.text = "?";
            }
            if (missingIcon != null) missingIcon.SetActive(missing);
        }

        private void OnDisable() => Release();

        private void Release()
        {
            if (!acquired) return;
            library.Deleted -= OnDeleted;
            library.Release(id);
            acquired = false;
            target.sprite = null;
            target.enabled = false;
        }
    }
}
