using System.IO;
using Modules.Save.Scripts.Interfaces;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Keeps the last save as text, like a file, and can fail like a full disk.
    /// </summary>
    public sealed class RoguelikeMemorySaveManager : ISaveManager
    {
        public string Json;
        public bool IsBroken;

        public string SavesDirectory => string.Empty;

        public void Save<T>(string profileId, T data, bool useLightEncryption = false, string encryptionKey = null) where T : class
        {
            if (IsBroken)
                throw new IOException("The disk is full.");

            Json = JsonConvert.SerializeObject(data);
        }

        public bool TryLoad<T>(string profileId, out T data, bool useLightEncryption = false, string encryptionKey = null) where T : class
        {
            data = Json == null ? null : JsonConvert.DeserializeObject<T>(Json);
            return data != null;
        }

        public bool Delete(string profileId)
        {
            Json = null;
            return true;
        }
    }
}
