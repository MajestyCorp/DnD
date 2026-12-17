using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace DnD
{
    // Character IDs can come from imported JSON. Never use them as arbitrary paths.
    internal sealed class AvatarStore
    {
        private readonly string folder;

        private readonly int size;

        public AvatarStore(string folder, int size)
        {
            this.folder = folder;
            this.size = size;
        }

        private static bool Valid(string id)
        {
            if (id == null || id.Length != 46 || id[13] != '_') return false;
            for (int i = 0; i < id.Length; ++i)
            {
                char c = id[i];
                if (i == 13 || (c >= '0' && c <= '9')) continue;
                if (i < 14 || c < 'a' || c > 'f') return false;
            }
            return true;
        }

        private string FileFor(string id)
        {
            if (!Valid(id)) throw new ArgumentException("Invalid portrait ID.");
            return Path.Combine(folder, id + ".png");
        }

        public List<string> ListIds()
        {
            var ids = new List<string>();
            if (!Directory.Exists(folder)) return ids;

            foreach (var file in Directory.EnumerateFiles(folder, "*.png"))
            {
                var id = Path.GetFileNameWithoutExtension(file);
                if (Valid(id)) ids.Add(id);
            }
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        public string Add(byte[] png, long utcMilliseconds)
        {
            Directory.CreateDirectory(folder);
            var ids = ListIds();
            if (ids.Count > 0)
            {
                var last = long.Parse(ids[ids.Count - 1].Substring(0, 13), CultureInfo.InvariantCulture);
                utcMilliseconds = Math.Max(utcMilliseconds, last + 1);
            }

            var id = utcMilliseconds.ToString("D13", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N");
            string file = FileFor(id);
            string temp = file + ".tmp";
            try
            {
                File.WriteAllBytes(temp, png);
                File.Move(temp, file);
                return id;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        public byte[] Read(string id)
        {
            if (!Valid(id)) return null;
            string path = FileFor(id);
            var info = new FileInfo(path);
            if (!info.Exists || info.Length < 33 || info.Length > 2 * 1024 * 1024) return null;
            var bytes = File.ReadAllBytes(path);
            // Only decode PNGs of the expected size, even if a file was replaced or damaged.
            byte[] header = {137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,(byte)(size >> 8),(byte)size,0,0,(byte)(size >> 8),(byte)size};
            for (int i = 0; i < header.Length; ++i)
                if (bytes[i] != header[i]) return null;
            return bytes;
        }

        public void Delete(string id) => File.Delete(FileFor(id));
    }
}
