using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DnD
{
    internal static class AndroidImagePicker
    {
        // Returns null on cancellation. Exceptions are reported by the calling popup.
        public static IEnumerator Pick(Action<Texture2D> complete)
        {
#if UNITY_EDITOR
            var path = UnityEditor.EditorUtility.OpenFilePanelWithFilters("Select portrait", "",
                new[] { "PNG / JPEG", "png,jpg,jpeg" });
            complete(string.IsNullOrEmpty(path) ? null : Decode(path));
            yield break;
#elif UNITY_ANDROID
            var path = Path.Combine(Application.temporaryCachePath, "portrait-" + Guid.NewGuid().ToString("N") + ".png");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var picker = new AndroidJavaClass("com.criongames.portraits.PortraitPicker");
            picker.CallStatic("pick", activity, path);
            try
            {
                // Don't count time spent in the system picker or with Unity suspended.
                const float pollInterval = .12f;
                const float timeout = 60f;
                var wait = new WaitForSecondsRealtime(pollInterval);
                float elapsed = 0;
                string result;
                while ((result = picker.CallStatic<string>("poll", path)) == null)
                {
                    if (elapsed >= timeout) throw new TimeoutException("Portrait picker timed out.");
                    yield return wait;
                    if (Application.isFocused) elapsed += pollInterval;
                }

                if (result == "error") throw new IOException("Cannot read selected image.");
                complete(result == "ok" ? Decode(path) : null);
            }
            finally
            {
                picker.CallStatic("release", activity, path);
            }
#else
            complete(null);
            yield break;
#endif
        }

        private static Texture2D Decode(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path), true))
                    throw new InvalidDataException();
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }
    }
}
