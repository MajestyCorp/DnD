using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DnD
{
    public sealed class CustomAvatarManager : MonoBehaviour, IInitializer
    {
        public static CustomAvatarManager Instance { get; private set; }
        public ImageLibrary Portraits { get; private set; }
        public ImageLibrary ItemIcons { get; private set; }

        public void InitializeSelf()
        {
            Instance = this;
            Portraits = new ImageLibrary("avatars", 512);
            ItemIcons = new ImageLibrary("item-icons", 128);
        }

        public void InitializeAfter() { }

        private void OnDestroy()
        {
            Portraits?.Dispose();
            ItemIcons?.Dispose();
            if (Instance == this) Instance = null;
        }
    }

    public sealed class ImageLibrary : IDisposable
    {
        public int Size { get; }
        public event Action<string> Deleted;

        private readonly AvatarStore store;
        private readonly Dictionary<string, Sprite> cache = new();
        private readonly Dictionary<string, int> users = new();

        internal ImageLibrary(string folder, int size)
        {
            Size = size;
            store = new AvatarStore(Path.Combine(Application.persistentDataPath, folder), size);
        }

        public List<string> ListIds() => store.ListIds();

        public string Save(Texture2D image)
        {
            if (image.width != Size || image.height != Size) throw new ArgumentException();
            var png = image.EncodeToPNG();
            if (png == null || png.Length == 0) throw new IOException("Cannot encode image.");
            return store.Add(png, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        public void Delete(string id)
        {
            store.Delete(id);
            Evict(id);
            Deleted?.Invoke(id);
        }

        // Each visible image owns one reference.
        public Sprite Acquire(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var sprite))
            {
                users[id]++;
                return sprite;
            }

            Texture2D texture = null;
            try
            {
                var bytes = store.Read(id);
                if (bytes == null) return null;
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes, true)) return null;
                texture.wrapMode = TextureWrapMode.Clamp;
                sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f),
                    100, 0, SpriteMeshType.FullRect);
                sprite.name = id;
                cache.Add(id, sprite);
                users.Add(id, 1);
                texture = null;
                return sprite;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Cannot load image: " + e.Message);
                return null;
            }
            finally
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
            }
        }

        public void Release(string id)
        {
            if (id != null && users.ContainsKey(id) && --users[id] == 0) Evict(id);
        }

        private void Evict(string id)
        {
            if (!cache.TryGetValue(id, out var sprite)) return;
            cache.Remove(id);
            users.Remove(id);
            UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }

        public void Dispose()
        {
            foreach (var id in new List<string>(cache.Keys)) Evict(id);
        }
    }
}
