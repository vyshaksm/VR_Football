#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class SaveSystemUtils
{
    [MenuItem("Save System/Clear Save Data")]
    public static void ClearSaveData()
    {
        string path = Path.Combine(Application.persistentDataPath, "playerdata.json");
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"<color=green>Deleted save file at {path}</color>");

            if (Application.isPlaying && DataPersistence.Instance != null)
            {
                DataPersistence.Instance.Load();
            }
        }
        else
        {
            Debug.Log("No save file found.");
        }
    }
}
#endif