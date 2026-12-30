using System;
using System.IO;
using System.Text;
using Modules.Save.Scripts.Interfaces;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Saves that survive an interrupted write: the new file is written aside and then takes the place of the old one,
    /// which stays as a backup. Encryption is not supported.
    /// </summary>
    public sealed class RoguelikeSaveManager : ISaveManager
    {
        public const string FILE_EXTENSION = ".json";
        public const string TEMP_EXTENSION = ".tmp";
        public const string BACKUP_EXTENSION = ".bak";
        public const string CORRUPT_EXTENSION = ".corrupt";

        public string SavesDirectory { get; }

        public RoguelikeSaveManager(string directory)
        {
            SavesDirectory = directory;
            Directory.CreateDirectory(directory);
        }

        public void Save<T>(string profileId, T data, bool useLightEncryption = false, string encryptionKey = null) where T : class
        {
            RejectEncryption(useLightEncryption);
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            string path = GetPath(profileId);
            string tempPath = path + TEMP_EXTENSION;
            string backupPath = path + BACKUP_EXTENSION;

            // Readable in the editor. On a device the file is written every turn, so it stays compact.
            Formatting formatting = UnityEngine.Application.isEditor ? Formatting.Indented : Formatting.None;
            WriteToDisk(tempPath, JsonConvert.SerializeObject(data, formatting));
            if (File.Exists(path))
            {
                File.Delete(backupPath);
                File.Move(path, backupPath);
            }

            File.Move(tempPath, path);
        }

        public bool TryLoad<T>(string profileId, out T data, bool useLightEncryption = false, string encryptionKey = null) where T : class
        {
            RejectEncryption(useLightEncryption);
            string path = GetPath(profileId);
            if (TryRead(path, out data))
                return true;

            // The write could stop after the old file was moved away. The temporary file is newer than the backup.
            bool isTempRestored = TryRead(path + TEMP_EXTENSION, out data);
            if (isTempRestored)
                PromoteTempFile(path);

            if (isTempRestored || TryRead(path + BACKUP_EXTENSION, out data))
            {
                UnityEngine.Debug.LogWarning($"[Roguelike] Save '{profileId}' was restored from a spare file.");
                return true;
            }

            KeepCorruptFile(path);
            return false;
        }

        public bool Delete(string profileId)
        {
            string path = GetPath(profileId);
            bool isFound = File.Exists(path);
            File.Delete(path);
            File.Delete(path + TEMP_EXTENSION);
            File.Delete(path + BACKUP_EXTENSION);
            return isFound;
        }

        private static bool TryRead<T>(string path, out T data) where T : class
        {
            data = null;
            if (!File.Exists(path))
                return false;

            try
            {
                data = JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
            }
            catch (JsonException exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Save file '{path}' is not readable: {exception.Message}");
            }

            return data != null;
        }

        // Finishes the stopped write. Otherwise the next save would start by erasing the only copy of the newest data.
        private static void PromoteTempFile(string path)
        {
            KeepCorruptFile(path);
            File.Delete(path);
            File.Move(path + TEMP_EXTENSION, path);
        }

        // The caller creates a new save after a failed load, so the unreadable one is put aside for recovery by hand.
        private static void KeepCorruptFile(string path)
        {
            if (File.Exists(path))
                File.Copy(path, path + CORRUPT_EXTENSION, true);
        }

        private static void WriteToDisk(string path, string text)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(text);
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static void RejectEncryption(bool useLightEncryption)
        {
            if (useLightEncryption)
                throw new NotSupportedException("Roguelike saves are not encrypted.");
        }

        private string GetPath(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId))
                throw new ArgumentException("Profile id is empty.", nameof(profileId));

            return Path.Combine(SavesDirectory, profileId + FILE_EXTENSION);
        }
    }
}
