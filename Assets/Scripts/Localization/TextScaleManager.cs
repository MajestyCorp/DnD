using System;
using UnityEngine;

namespace DnD
{
    public sealed class TextScaleManager : MonoBehaviour, IInitializer
    {
        public const int MinPercent = 90;
        public const int MaxPercent = 200;
        public const int DefaultPercent = 100;
        public const int Step = 5;
        private const string Preference = "TextScalePercent";

        public static TextScaleManager Instance { get; private set; }
        public static event Action OnTextScaleChanged;
        public int Percent { get; private set; } = DefaultPercent;

        public void InitializeSelf()
        {
            Instance = this;
            Percent = Normalize(PlayerPrefs.GetInt(Preference, DefaultPercent));
        }

        public void InitializeAfter() => OnTextScaleChanged?.Invoke();

        private static int Normalize(int percent) =>
            Mathf.RoundToInt(Mathf.Clamp(percent, MinPercent, MaxPercent) / (float)Step) * Step;

        public void SetPercent(int percent)
        {
            percent = Normalize(percent);
            if (Percent == percent) return;
            Percent = percent;
            PlayerPrefs.SetInt(Preference, Percent);
            OnTextScaleChanged?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            OnTextScaleChanged = null;
        }
    }
}
