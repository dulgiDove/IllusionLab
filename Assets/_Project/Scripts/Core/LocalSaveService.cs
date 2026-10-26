using System;
using System.IO;
using UnityEngine;

namespace IllusionGame.Core
{
    public static class LocalSaveService
    {
        private const string SettingsFileName = "settings.json";
        private const string CollectionFileName = "collection.json";

        public static string SettingsPath => Path.Combine(Application.persistentDataPath, SettingsFileName);
        public static string CollectionPath => Path.Combine(Application.persistentDataPath, CollectionFileName);

        public static SettingsData LoadSettings()
        {
            return Load(SettingsPath, () => new SettingsData());
        }

        public static void SaveSettings(SettingsData data)
        {
            Save(SettingsPath, data);
        }

        public static CollectionData LoadCollection()
        {
            return Load(CollectionPath, () => new CollectionData());
        }

        public static void SaveCollection(CollectionData data)
        {
            Save(CollectionPath, data);
        }

        private static T Load<T>(string path, Func<T> fallback) where T : class
        {
            try
            {
                if (!File.Exists(path))
                    return fallback();

                var value = JsonUtility.FromJson<T>(File.ReadAllText(path));
                return value ?? fallback();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load local save '{path}'. Defaults will be used. {exception.Message}");
                return fallback();
            }
        }

        private static void Save<T>(string path, T data)
        {
            try
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                var temporaryPath = path + ".tmp";
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temporaryPath, path);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Could not save local data '{path}'. {exception.Message}");
            }
        }
    }
}
