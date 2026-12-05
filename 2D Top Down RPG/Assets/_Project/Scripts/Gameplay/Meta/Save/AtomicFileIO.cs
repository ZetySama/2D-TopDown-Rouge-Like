using System;
using System.IO;
using System.Text;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Crash-safe text file writing: temp file, then File.Replace (atomic, keeps the previous good file as .bak).
    /// A corrupt existing file never overwrites a good .bak.
    /// </summary>
    public static class AtomicFileIO
    {
        public const string TempSuffix = ".tmp";
        public const string BackupSuffix = ".bak";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        /// <param name="isValid">Validates the current file content; only valid content is promoted to .bak.</param>
        public static void Write(string path, string text, Func<string, bool> isValid = null)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + TempSuffix;
            string bak = path + BackupSuffix;

            using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Utf8.GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            if (!File.Exists(path)) { File.Move(tmp, path); return; }

            bool currentIsGood = isValid == null || isValid(File.ReadAllText(path, Utf8));
            if (!currentIsGood) { File.Delete(path); File.Move(tmp, path); return; }

            try
            {
                File.Replace(tmp, path, bak);
            }
            catch (Exception e) when (e is IOException || e is PlatformNotSupportedException || e is UnauthorizedAccessException)
            {
                File.Copy(path, bak, true);
                File.Delete(path);
                File.Move(tmp, path);
            }
        }

        public static bool TryReadText(string path, out string text)
        {
            text = null;
            try
            {
                if (!File.Exists(path)) return false;
                text = File.ReadAllText(path, Utf8);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
