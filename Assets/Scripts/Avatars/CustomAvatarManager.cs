using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DnD
{
    public sealed class CustomAvatarManager : MonoBehaviour, IInitializer
    {
        public static CustomAvatarManager Instance { get; private set; }
        public event Action<string> Deleted;

        private AvatarStore store;
        private readonly Dictionary<string, Sprite> cache = new();
        private readonly Dictionary<string, int> users = new();

        public void InitializeSelf()
        {
            Instance = this;
            store = new AvatarStore(Path.Combine(Application.persistentDataPath, "avatars"));
        }

        public void InitializeAfter() { }

        public List<string> ListIds() => store.ListIds();

        public string Save(Texture2D portrait)
        {
            if (portrait.width != 512 || portrait.height != 512) throw new ArgumentException();
            var png = portrait.EncodeToPNG();
            if (png == null || png.Length == 0) throw new IOException("Cannot encode portrait.");
            return store.Add(png, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        public void Delete(string id)
        {
            store.Delete(id);
            Evict(id);
            Deleted?.Invoke(id);
        }

        // Each visible avatar or gallery tile owns one reference.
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
                sprite = Sprite.Create(texture, new Rect(0, 0, 512, 512), new Vector2(.5f, .5f),
                    100, 0, SpriteMeshType.FullRect);
                sprite.name = id;
                cache.Add(id, sprite);
                users.Add(id, 1);
                texture = null;
                return sprite;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Cannot load portrait: " + e.Message);
                return null;
            }
            finally
            {
                if (texture != null) Destroy(texture);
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
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private void OnDestroy()
        {
            foreach (var id in new List<string>(cache.Keys)) Evict(id);
            if (Instance == this) Instance = null;
        }
    }
}
