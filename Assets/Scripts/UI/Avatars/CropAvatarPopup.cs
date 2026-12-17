using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DnD.UI
{
    public sealed class CropAvatarPopup : Frame, IDragHandler, IBeginDragHandler, IScrollHandler
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private RawImage preview;
        [SerializeField] private Slider zoom;
        [SerializeField] private Button zoomOut;
        [SerializeField] private Button zoomIn;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button applyButton;

        private ImageLibrary library;
        private Texture2D source;
        private Vector2 center = new(.5f, .5f);
        private float lastDistance;
        private bool dragging;
        private Action<string> selected;

        protected override void Awake()
        {
            InvokeShowEvents = false;
            base.Awake();
            zoom.onValueChanged.AddListener(_ => Refresh());
            zoomOut.onClick.AddListener(() => ChangeZoom(-.25f));
            zoomIn.onClick.AddListener(() => ChangeZoom(.25f));
            cancelButton.onClick.AddListener(ButtonHide);
            applyButton.onClick.AddListener(Apply);
        }

        public void Open(Texture2D texture, ImageLibrary destination, Action<string> onSelected)
        {
            ReleaseSource();
            center = new Vector2(.5f, .5f);
            lastDistance = 0;
            dragging = false;
            library = destination;
            source = texture;
            source.wrapMode = TextureWrapMode.Clamp;
            source.filterMode = FilterMode.Bilinear;
            preview.texture = source;
            selected = onSelected;
            zoom.SetValueWithoutNotify(1);
            Show();
            FitContent();
            Refresh();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (source != null) FitContent();
        }

        private void FitContent()
        {
            var area = ((RectTransform)content.parent).rect;
            if (area.width <= 0 || area.height <= 0) return;
            content.localScale = Vector3.one * Mathf.Min(1f,
                area.width / content.rect.width, area.height / content.rect.height);
        }

        private void ChangeZoom(float delta)
        {
            SoundManager.Instance.PlayClick();
            zoom.value += delta;
        }

        private void OnDisable() => ReleaseSource();

        private void ReleaseSource()
        {
            library = null;
            selected = null;
            if (source == null) return;
            preview.texture = null;
            Destroy(source);
            source = null;
        }

        private void Refresh()
        {
            float side = Mathf.Min(source.width, source.height) / zoom.value;
            var size = new Vector2(side / source.width, side / source.height);
            center = Vector2.Max(size * .5f, Vector2.Min(center, Vector2.one - size * .5f));
            preview.uvRect = new Rect(center - size * .5f, size);
        }

        private bool Inside(Vector2 point, Camera camera) =>
            RectTransformUtility.RectangleContainsScreenPoint(preview.rectTransform, point, camera);

        public void OnBeginDrag(PointerEventData e) => dragging = Inside(e.pressPosition, e.pressEventCamera);

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || lastDistance > 0) return;
            var rect = preview.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var now)
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position - e.delta, e.pressEventCamera, out var prev)) return;
            center -= Vector2.Scale((now - prev) / rect.rect.width, preview.uvRect.size);
            Refresh();
        }

        public void OnScroll(PointerEventData e) => zoom.value += Mathf.Sign(e.scrollDelta.y) * .15f;

        private void Update()
        {
            var screen = Touchscreen.current;
            float distance = 0;
            if (screen != null && screen.touches.Count >= 2 &&
                screen.touches[0].press.isPressed && screen.touches[1].press.isPressed)
            {
                var a = screen.touches[0].position.ReadValue();
                var b = screen.touches[1].position.ReadValue();
                var canvas = preview.canvas.rootCanvas;
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                if (Inside(a, camera) && Inside(b, camera)) distance = Vector2.Distance(a, b);
            }
            if (distance > 0 && lastDistance > 0) zoom.value *= distance / lastDistance;
            lastDistance = distance;
        }

        private void Apply()
        {
            if (!IsVisible) return;
            SoundManager.Instance.PlayClick();
            string id;
            int size = library.Size;
            var previous = RenderTexture.active;
            var previousSrgb = GL.sRGBWrite;
            RenderTexture target = null;
            Texture2D portrait = null;
            try
            {
                target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                var crop = preview.uvRect;
                Graphics.Blit(source, target, crop.size, crop.position);
                RenderTexture.active = target;
                portrait = new Texture2D(size, size, TextureFormat.RGBA32, false);
                portrait.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                id = library.Save(portrait);
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                ConfirmPopup.TryShowMessage(LocalizationManager.Get("avatar.saveError"));
                return;
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgb;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (portrait != null) Destroy(portrait);
            }
            var callback = selected;
            Hide();
            callback?.Invoke(id);
        }
    }
}
