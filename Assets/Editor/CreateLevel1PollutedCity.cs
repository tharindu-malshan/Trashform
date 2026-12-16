using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class CreateLevel1PollutedCity
{
    private const string Source = "Assets/Scenes/Level1_CleanCity/Level1_CleanCity.unity";
    private const string Folder = "Assets/Scenes/Level1_PollutedCity";
    private const string Destination = Folder + "/Level1_PollutedCity.unity";

    [MenuItem("TRASHFORM/Create Level 1 Polluted City")]
    private static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before creating the polluted city.");
            return;
        }

        Scene source = SceneManager.GetSceneByPath(Source);
        if (source.IsValid() && source.isDirty)
        {
            Debug.LogWarning("CleanCity has unsaved changes. Save or close it before copying.");
            return;
        }

        if (File.Exists(Destination) || File.Exists(Destination + ".meta"))
        {
            Debug.LogWarning("Refusing to overwrite an existing scene or metadata at " + Destination);
            return;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Level1_PollutedCity");

        if (!AssetDatabase.IsValidFolder(Folder) || !AssetDatabase.CopyAsset(Source, Destination))
        {
            Debug.LogError("Could not copy CleanCity to " + Destination);
            return;
        }

        Scene previous = SceneManager.GetActiveScene();
        Scene copy = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Additive);
        try
        {
            if (!SceneManager.SetActiveScene(copy))
            {
                Debug.LogError("Could not activate the copied scene. No decorations were added.");
                return;
            }

            new GameObject("Level1_PollutionDecor");
            if (!EditorSceneManager.SaveScene(copy))
            {
                Debug.LogError("Save the polluted scene manually. It remains open with unsaved changes.");
                return;
            }
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
        }

        EditorSceneManager.CloseScene(copy, true);
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination));
        Debug.Log("Created " + Destination);
    }
}
