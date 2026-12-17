using System;
using System.Collections;
using System.Linq;
using DnD.Profiles;
using UnityEngine;

namespace DnD.UI
{
    public sealed class SelectAvatarPopup : SelectIconPopup
    {
        [SerializeField] private CustomAvatarGroup customGroupPrefab;
        [SerializeField] private CropAvatarPopup crop;

        private CustomAvatarGroup custom;
        private Action<int, int, string> onSelected;
        private int session;
        private bool picking;

        protected override void Awake()
        {
            InvokeShowEvents = false;
            base.Awake();
        }

        public override void InitializeSelf() => InitializeTemplate();

        public void OpenPortraits(ItemIconsProfile profile, Action<int, int, string> callback)
        {
            onSelected = callback;
            Open(profile, (group, index) => callback(group, index, null));
        }

        protected override void OnShowAction()
        {
            session++;
            base.OnShowAction();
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
            custom = Instantiate(customGroupPrefab, GroupContent);
            try
            {
                custom.Build(CustomAvatarManager.Instance.ListIds(), Pick, SelectPortrait, ConfirmDelete, editing);
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                ConfirmPopup.TryShowMessage(LocalizationManager.Get("avatar.readError"));
            }
        }

        private void SelectPortrait(string id)
        {
            var store = CustomAvatarManager.Instance;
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
                crop.Open(texture, SelectPortrait);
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
            int count = CharacterManager.Instance.GetCharacters().Count(hero => hero.customAvatarId == id);
            var prompt = count == 0 ? LocalizationManager.Get("avatar.delete")
                : LocalizationManager.Format("avatar.deleteUsed", count);
            ConfirmPopup.Popup(prompt, () =>
            {
                if (this == null || request != session || !IsVisible) return;
                try
                {
                    CustomAvatarManager.Instance.Delete(id);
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
    }
}
