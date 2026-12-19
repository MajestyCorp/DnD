using System;
using System.Collections.Generic;
using UnityEngine;

namespace DnD
{
    // Names are JSON and PlayerPrefs keys. Values are serialized by Unity.
    public enum ESource { PHB = 0, XGTE = 1, TCOE = 2, SACOC = 3, SCAG = 4, EEPC = 5, SCPC = 6 }

    public sealed class SourceManager : MonoBehaviour, IInitializer
    {
        public static SourceManager Instance { get; private set; }
        public static event Action Changed;
        private readonly HashSet<ESource> enabledBooks = new();

        private static string Key(ESource book) => "Source." + book;

        public void InitializeSelf()
        {
            Instance = this;
            enabledBooks.Clear();
            foreach (ESource book in Enum.GetValues(typeof(ESource)))
                if (book != ESource.PHB && PlayerPrefs.GetInt(Key(book), 0) == 1)
                    enabledBooks.Add(book);
        }

        public void InitializeAfter() { }

        public static bool IsEnabled(ESource book) =>
            book == ESource.PHB || (Instance != null && Instance.enabledBooks.Contains(book));

        // Character options without source metadata belong to the base rules.
        public static bool Allows(ESource[] books)
        {
            if (books == null || books.Length == 0) return true;
            foreach (var book in books)
                if (IsEnabled(book)) return true;
            return false;
        }

        public void SetEnabled(ESource book, bool value)
        {
            if (book == ESource.PHB || value == IsEnabled(book)) return;
            if (value) enabledBooks.Add(book);
            else enabledBooks.Remove(book);
            PlayerPrefs.SetInt(Key(book), value ? 1 : 0);
            Changed?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Changed = null;
        }
    }
}
