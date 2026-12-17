using DnD.Profiles;
using DnD.UI.Inventory;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DnD.UI
{
    public class SelectIconPopup : Frame, IInitializer
    {
        public static SelectIconPopup Instance { get; private set; }

        [SerializeField]
        private RectTransform content;
        [SerializeField]
        private ItemGalleryGroup prefab;

        [SerializeField] private CustomAvatarGroup customGroupPrefab;
        [SerializeField] private CropAvatarPopup crop;

        private CustomAvatarGroup custom;
        private Action<int, int, string> onSelected;
        private int session;
        private bool picking;

        protected virtual ImageLibrary Library => CustomAvatarManager.Instance.ItemIcons;

        protected virtual string DeleteMessage(string id) => LocalizationManager.Get("itemIcon.delete");

        private ItemIconsProfile profile;
        private readonly List<ItemGalleryGroup> groups = new();

        public static void Popup(ItemIconsProfile profile, Action<int, int, string> callback)
        {
            Instance.Open(profile, callback);
        }

        protected void Open(ItemIconsProfile profile, Action<int, int, string> callback)
        {
            if (profile == null) return;
            this.profile = profile;
            onSelected = callback;
            ButtonShow();
        }

        public virtual void InitializeSelf()
        {
            Instance = this;

            InitializeTemplate();
        }

        protected void InitializeTemplate() { prefab.gameObject.SetActive(false); }

        public void InitializeAfter() { }

        protected override void OnShowAction()
        {
            session++;
            base.OnShowAction();
            ClearItems();
            BuildItems();
            BuildCustom();
        }

        protected override void OnHideAction()
        {
            session++;
            picking = false;
            onSelected = null;
            crop.Hide();
            if (custom != null) Destroy(custom.gameObject);
            base.OnHideAction();
        }

        private void BuildCustom(bool editing = false)
        {
            if (custom != null)
            {
                custom.gameObject.SetActive(false);
                Destroy(custom.gameObject);
            }
            custom = Instantiate(customGroupPrefab, content);
            try
            {
                var grid = prefab.GetComponent<UnityEngine.UI.GridLayoutGroup>();
                custom.Build(Library, grid, Pick, SelectCustom, ConfirmDelete, editing);
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                ConfirmPopup.TryShowMessage(LocalizationManager.Get("avatar.readError"));
            }
        }

        private void SelectCustom(string id)
        {
            var store = Library;
            if (store.Acquire(id) == null)
            {
                ConfirmPopup.TryShowMessage(LocalizationManager.Get("avatar.readError"));
                return;
            }
            try
            {
                onSelected?.Invoke(-1, -1, id);
            }
            finally
            {
                store.Release(id);
            }
            Hide();
        }

        private void Pick()
        {
            if (picking || crop.IsVisible || !IsVisible) return;
            picking = true;
            // The manager outlives the popup if Android suspends Unity.
            CustomAvatarManager.Instance.StartCoroutine(WaitForPicker(session));
        }

        private IEnumerator WaitForPicker(int request)
        {
            var picker = AndroidImagePicker.Pick(texture =>
            {
                if (texture == null) return;
                if (this == null || request != session || !IsVisible)
                {
                    Destroy(texture);
                    return;
                }
                crop.Open(texture, Library, SelectCustom);
            });
            try
            {
                while (this != null && request == session && IsVisible)
                {
                    try
                    {
                        if (!picker.MoveNext()) break;
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning(e.Message);
                        if (this != null && request == session)
                            ConfirmPopup.TryShowMessage(LocalizationManager.Get("avatar.readError"));
                        break;
                    }
                    yield return picker.Current;
                }
            }
            finally
            {
                if (this != null && request == session) picking = false;
                (picker as IDisposable)?.Dispose();
            }
        }

        private void ConfirmDelete(string id)
        {
            int request = session;
            ConfirmPopup.Popup(DeleteMessage(id), () =>
            {
                if (this == null || request != session || !IsVisible) return;
                try
                {
                    Library.Delete(id);
                    BuildCustom(editing: true);
                }
                catch (Exception e)
                {
                    Debug.LogWarning(e.Message);
                    StartCoroutine(ShowDeleteError(request));
                }
            });
        }

        private IEnumerator ShowDeleteError(int request)
        {
            yield return new WaitForSecondsRealtime(AnimationTime + .05f);
            if (request == session) ConfirmPopup.TryShowMessage(LocalizationManager.Get("ui.deleteFailed"));
        }

        private void ClearItems()
        {
            for(var i=0;i<groups.Count;i++)
            {
                Destroy(groups[i].gameObject);
            }

            groups.Clear();
        }

        private void BuildItems()
        {
            var items = profile.Groups;

            for (var i = 0; i < items.Count; i++)
            {
                var data = items[i];
                var group = Instantiate(prefab, content);

                group.Initialize(data, i, OnItemSelected);
                groups.Add(group);
            }
        }

        private void OnItemSelected(int group, int id)
        {
            onSelected?.Invoke(group, id, null);
            Hide();
        }

        public void Close()
        {
            ButtonHide();
        }
    }
}
