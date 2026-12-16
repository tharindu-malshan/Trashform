using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class ConnectPollutedCity
{
    const string City = "Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity";
    const string Original = "Assets/Scenes/Level1_CleanCity/Level1_CleanCity.unity";
    const string Recycling = "Assets/Scenes/Level2_Recycle/Level2_Recycle.unity";
    const string Label = "Connect Polluted City to Level 2";

    static T[] Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static void ValidateSpawner(WasteCollector[] items)
    {
        var scene = EditorSceneManager.OpenPreviewScene(Recycling);
        try
        {
            var spawner = Find<Level2WasteSpawner>(scene).Single();
            var sorting = spawner.sortingManager;
            Check(!Find<WasteInventoryManager>(scene).Any() && spawner.enabled && spawner.spawnPoint &&
                sorting && sorting.maxLives == 5 && sorting.scoreText && sorting.livesText &&
                sorting.gameOverPanel && sorting.levelCompletePanel, "Check Level 2 inventory, spawner and sorting links.");
            foreach (var type in items.Select(c => c.wasteItemType).Distinct())
            {
                var prefab = type switch
                {
                    WasteItemType.PlasticBottle => spawner.plasticBottlePrefab,
                    WasteItemType.SodaCan => spawner.sodaCanPrefab,
                    WasteItemType.Newspaper => spawner.newspaperPrefab,
                    WasteItemType.CardboardBox => spawner.cardboardBoxPrefab,
                    WasteItemType.GlassBottle => spawner.glassBottlePrefab,
                    _ => null
                };
                Check(prefab, "Missing Level 2 spawn prefab for " + type);
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static Button CopyButton(Transform panel)
    {
        var source = EditorSceneManager.OpenPreviewScene(Original);
        try
        {
            var template = Find<WasteScoreManager>(source).Single().levelCompletePanel
                .transform.Find("ContinueButton").GetComponent<Button>();
            Check(template && template.onClick.GetPersistentEventCount() == 1 &&
                template.onClick.GetPersistentMethodName(0) == nameof(LevelTransitionManager.LoadLevel2),
                "CleanCity's ContinueButton wiring has changed.");
            var button = Object.Instantiate(template, panel, false);
            Undo.RegisterCreatedObjectUndo(button.gameObject, Label);
            button.name = template.name;
            // The template listener points into CleanCity. Never retain a cross-scene target.
            button.onClick = new Button.ButtonClickedEvent();
            return button;
        }
        finally { EditorSceneManager.ClosePreviewScene(source); }
    }

    static EditorBuildSettingsScene[] Ordered(EditorBuildSettingsScene[] scenes)
    {
        var list = scenes.Where(s => s.path != City && s.path != Recycling).ToList();
        int first = list.FindIndex(s => s.enabled);
        if (first < 0) first = list.Count;
        list.Insert(first, new EditorBuildSettingsScene(City, true));
        list.Insert(first + 1, new EditorBuildSettingsScene(Recycling, true));
        return list.ToArray();
    }

    static bool Ready(EditorBuildSettingsScene[] scenes) =>
        scenes.Where(s => s.enabled).Take(2).Select(s => s.path).SequenceEqual(new[] { City, Recycling }) &&
        scenes.Count(s => s.path == City || s.path == Recycling) == 2;

    static void UpdateScenes()
    {
        var profile = BuildProfile.GetActiveBuildProfile();
        var global = EditorBuildSettings.globalScenes;
        var local = profile && profile.overrideGlobalScenes ? profile.scenes : null;
        bool updateGlobal = !Ready(global);
        bool updateLocal = local != null && !Ready(local);
        try
        {
            if (updateGlobal) EditorBuildSettings.globalScenes = Ordered(global);
            if (updateLocal) profile.scenes = Ordered(local);
            Check(Ready(EditorBuildSettings.globalScenes) && Ready(EditorBuildSettings.scenes) &&
                (local == null || Ready(profile.scenes)), "Unity did not accept the required scene order.");
            if (updateLocal)
            {
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssetIfDirty(profile);
            }
        }
        catch
        {
            if (updateGlobal) EditorBuildSettings.globalScenes = global;
            if (updateLocal) profile.scenes = local;
            throw;
        }
    }

    [MenuItem("TRASHFORM/Progression/Connect Polluted City to Level 2")]
    static void Connect()
    {
        var city = SceneManager.GetActiveScene();
        int group = -1;
        try
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !PrefabStageUtility.GetCurrentPrefabStage() && SceneManager.sceneCount == 1 && city.path == City,
                "Open only " + City + " in Edit Mode, outside Prefab Mode.");
            var score = Find<WasteScoreManager>(city).Single();
            var inventory = Find<WasteInventoryManager>(city);
            Check(inventory.Length == 1 && inventory[0].isActiveAndEnabled && !inventory[0].transform.parent,
                "Expected one active root WasteInventoryManager. No extra manager will be created.");
            Check(score.isActiveAndEnabled && score.wasteParent && score.wasteScoreText && score.levelCompletePanel &&
                score.levelCompletePanel.GetComponentInParent<GraphicRaycaster>(true) &&
                Find<EventSystem>(city).Any(e => e.isActiveAndEnabled), "Missing score, panel or UI input references.");
            var items = score.wasteParent.Cast<Transform>().Select(t => t.GetComponent<WasteCollector>()).ToArray();
            Check(items.Length > 0 && items.All(c => c && c.isActiveAndEnabled &&
                c.GetComponents<Collider>().Any(k => k.enabled && k.isTrigger)), "Check WasteObjects collectors and triggers.");
            ValidateSpawner(items);

            var panel = score.levelCompletePanel.transform;
            var child = panel.Find("ContinueButton");
            var managers = Find<LevelTransitionManager>(city);
            Check(managers.Length <= 1 && (!managers.Any() || managers[0].isActiveAndEnabled),
                "Resolve conflicting transition managers first.");
            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Label);
            var manager = managers.SingleOrDefault();
            if (!manager)
            {
                var root = new GameObject("LevelTransitionManager");
                Undo.RegisterCreatedObjectUndo(root, Label);
                manager = Undo.AddComponent<LevelTransitionManager>(root);
            }
            var button = child ? child.GetComponent<Button>() : CopyButton(panel);
            Check(button && button.gameObject.scene == city && button.gameObject.activeSelf && button.enabled &&
                button.interactable && button.targetGraphic, "Check the existing ContinueButton.");
            if (button.onClick.GetPersistentEventCount() == 0)
            {
                Undo.RegisterCompleteObjectUndo(button, Label);
                UnityEventTools.AddPersistentListener(button.onClick, manager.LoadLevel2);
                EditorUtility.SetDirty(button);
            }
            Check(button.onClick.GetPersistentEventCount() == 1 && button.onClick.GetPersistentTarget(0) == manager &&
                button.onClick.GetPersistentMethodName(0) == nameof(LevelTransitionManager.LoadLevel2) &&
                button.onClick.GetPersistentListenerState(0) != UnityEngine.Events.UnityEventCallState.Off,
                "Unexpected ContinueButton listener. Existing actions were preserved.");

            UpdateScenes();
            EditorSceneManager.MarkSceneDirty(city);
            Undo.CollapseUndoOperations(group);
            Debug.Log($"Connected {items.Length} pickups to Level 2. Save PollutedCity with Ctrl+S.", button);
        }
        catch (Exception e)
        {
            if (group >= 0) Undo.RevertAllDownToGroup(group);
            Debug.LogError(Label + " stopped. " + e.Message);
        }
    }
}
