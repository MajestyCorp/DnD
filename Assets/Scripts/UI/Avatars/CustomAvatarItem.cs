using System;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    public sealed class CustomAvatarItem : MonoBehaviour
    {
        private ImageLibrary library;
        private string id;
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject missing;
        [SerializeField] private GameObject remove;
        private bool loaded;
        private bool visible;

        public void Bind(ImageLibrary library, string id, Action click)
        {
            this.library = library;
            this.id = name = id;
            button.onClick.AddListener(() =>
            {
                SoundManager.Instance.PlayClick();
                click();
            });
            icon.enabled = false;
            missing.SetActive(false);
            SetEditing(false);
            gameObject.SetActive(true);
        }

        public void SetEditing(bool value) => remove.SetActive(value);

        public bool SetVisible(bool show)
        {
            if (show == visible) return false;
            visible = show;
            if (!show)
            {
                Release();
                return false;
            }

            icon.sprite = library.Acquire(id);
            loaded = icon.sprite != null;
            icon.enabled = loaded;
            missing.SetActive(!loaded);
            return true;
        }

        private void Release()
        {
            if (!loaded) return;
            if (icon != null)
            {
                icon.enabled = false;
                icon.sprite = null;
            }
            library.Release(id);
            loaded = false;
        }

        private void OnDestroy() => Release();
    }
}
