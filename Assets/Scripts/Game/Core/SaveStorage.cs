using System;
using System.IO;
using UnityEngine;

namespace com.FortunePunch.Core
{
    public interface ISaveStorage
    {
        T Load<T>(string key) where T : class;
        void Save<T>(string key, T data) where T : class;
    }

    // JSON-файл на каждый ключ в persistentDataPath, запись через временный файл.
    public sealed class JsonFileStorage : ISaveStorage
    {
        private readonly string _folder;

        public JsonFileStorage(string folder = null) => _folder = folder ?? Application.persistentDataPath;

        public T Load<T>(string key) where T : class
        {
            var path = PathFor(key);
            return Read<T>(path) ?? Read<T>(path + ".tmp");
        }

        public void Save<T>(string key, T data) where T : class
        {
            var path = PathFor(key);
            var temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Не удалось записать {key}: {e.Message}");
            }
        }

        private string PathFor(string key) => Path.Combine(_folder, key + ".json");

        private static T Read<T>(string path) where T : class
        {
            try
            {
                return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Файл {Path.GetFileName(path)} не прочитан: {e.Message}");
                return null;
            }
        }
    }
}
