using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class TransferLevel1Player
{
    const string Source = "Assets/Scenes/Level1_CleanCity/Level1_CleanCity.unity";
    const string Destination = "Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity";
    const string Model = "TRASHFORM_Player";
    const string Action = "Upgrade Polluted City Player";

    static T[] Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

    static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    [MenuItem("TRASHFORM/Polluted City/Upgrade Player from CleanCity")]
    static void Transfer()
    {
        Scene city = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            SceneManager.sceneCount != 1 || city.path != Destination ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("In Edit Mode, open only " + Destination + " outside Prefab Mode.");
            return;
        }

        try
        {
            var movements = Find<PlayerMovement>(city);
            Require(movements.Length == 1, "Expected one existing movement controller.");
            var move = movements[0];
            var player = move.gameObject;
            var cc = player.GetComponent<CharacterController>();
            var all = Find<Transform>(city);
            Require(!player.transform.parent && move.isActiveAndEnabled && cc && cc.enabled &&
                Find<CharacterController>(city).Length == 1 &&
                !all.Any(t => t.gameObject != player && (t.name == "Player" || t.CompareTag("Player"))) &&
                Find<CameraFollow>(city).Any(c => c.target == player.transform),
                "Unexpected Player or camera hierarchy. No changes made.");
            Require(!all.Any(t => t.name == Model) && !Find<PlayerAnimationController>(city).Any(),
                "Player model or animation script already present. Skipping to prevent duplicates.");
            var visual = player.transform.Find("PlayerVisual");
            Require(visual && visual.GetComponent<MeshRenderer>() && !visual.GetComponent<CapsuleCollider>().enabled,
                "Expected the existing PlayerVisual placeholder with its collider disabled.");
            var inventory = Find<WasteInventoryManager>(city);
            Require(inventory.Length == 0 || (inventory.Length == 1 && inventory[0].isActiveAndEnabled),
                "Resolve duplicate or inactive inventory managers first.");
            Require(Find<WasteScoreManager>(city).Any(s => s.isActiveAndEnabled && s.wasteParent && s.wasteScoreText)
                && Find<WasteCollector>(city).Length > 0, "Missing score or collectible setup.");

            var spawn = SafeSpawn(city, cc);
            var data = ReadSource(move, cc);
            Apply(city, player, visual.GetComponent<MeshRenderer>(), data, spawn, inventory.Length == 0);
        }
        catch (Exception e) { Debug.LogError(Action + " stopped. " + e.Message); }
    }

    // Keep only asset references and values after closing the read-only source.
    sealed class Setup
    {
        public GameObject prefab;
        public RuntimeAnimatorController controller;
        public Avatar avatar;
        public Vector3 position, scale;
        public Quaternion rotation;
        public float threshold, turnSpeed;
        public int layer;
        public string tag;
    }

    static Setup ReadSource(PlayerMovement current, CharacterController cc)
    {
        Scene source = EditorSceneManager.OpenPreviewScene(Source);
        try
        {
            var move = Find<PlayerMovement>(source).Single();
            var root = move.transform;
            var original = move.GetComponent<CharacterController>();
            var animation = move.GetComponent<PlayerAnimationController>();
            var model = root.Find(Model);
            Require(root.name == "Player" && root.childCount == 2 && root.Find("PlayerVisual") &&
                model && animation && animation.enabled && animation.playerAnimator &&
                animation.playerAnimator.transform == model && !root.Find("PlayerVisual").GetComponent<MeshRenderer>().enabled,
                "CleanCity's Player hierarchy has changed. Review it before transferring.");
            Require(original && original.height == cc.height && original.radius == cc.radius &&
                original.center == cc.center && original.skinWidth == cc.skinWidth &&
                original.stepOffset == cc.stepOffset && original.slopeLimit == cc.slopeLimit &&
                original.minMoveDistance == cc.minMoveDistance && current.moveSpeed == move.moveSpeed &&
                current.gravity == move.gravity && root.gameObject.layer == current.gameObject.layer &&
                root.tag == current.tag && current.transform.lossyScale == Vector3.one,
                "Player settings differ. Existing gameplay settings were left intact.");
            var animator = animation.playerAnimator;
            var controller = animator.runtimeAnimatorController;
            Require(controller && animator.enabled && animator.avatar && animator.avatar.isValid &&
                controller.animationClips.Any(c => c && c.name.EndsWith("TRASHFORM_Idle")) &&
                controller.animationClips.Any(c => c && c.name.EndsWith("TRASHFORM_Walk")) &&
                controller is UnityEditor.Animations.AnimatorController graph &&
                graph.parameters.Any(p => p.name == "IsWalking" && p.type == AnimatorControllerParameterType.Bool),
                "Missing source Avatar, controller, Idle/Walk clips or IsWalking parameter.");
            var asset = PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject);
            Require(asset && asset.GetComponent<Animator>() && EditorUtility.IsPersistent(asset) &&
                Find<WasteInventoryManager>(source).Length == 1, "Source model or inventory setup changed.");
            return new Setup {
                prefab = asset, controller = controller, avatar = animator.avatar,
                position = model.localPosition, rotation = model.localRotation, scale = model.localScale,
                threshold = animation.movementThreshold, turnSpeed = animation.rotationSpeed,
                tag = model.tag, layer = model.gameObject.layer
            };
        }
        finally { EditorSceneManager.ClosePreviewScene(source); }
    }

    static Vector3 SafeSpawn(Scene city, CharacterController cc)
    {
        Physics.SyncTransforms();
        var road = Find<BoxCollider>(city).Single(c => c.name == "MainRoad" && c.enabled && !c.isTrigger);
        var blocks = new List<Bounds>();
        foreach (var c in Find<Collider>(city))
            if (c.enabled && c.gameObject.activeInHierarchy && !c.transform.IsChildOf(cc.transform))
                blocks.Add(c.bounds);
        foreach (var r in Find<Renderer>(city))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(cc.transform)) continue;
            // Generated decor is batched across the city. Test its individual triangles.
            var filter = r.GetComponent<MeshFilter>();
            if (r.transform.root.name == "Level1_PollutionDecor" && filter && filter.sharedMesh)
            {
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices.Select(v => r.transform.TransformPoint(v)).ToArray();
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var b = new Bounds(vertices[indices[i]], Vector3.zero);
                    b.Encapsulate(vertices[indices[i+1]]);
                    b.Encapsulate(vertices[indices[i+2]]);
                    blocks.Add(b);
                }
            }
            else blocks.Add(r.bounds);
        }
        var waste = Find<WasteCollector>(city);
        for (int i = 0; i <= 20; i++)
        {
            float z = (i % 2 == 0 ? 1 : -1) * ((i+1)/2);
            var ray = new Ray(road.bounds.center + Vector3.forward*z + Vector3.up*5, Vector3.down);
            if (!road.Raycast(ray, out var hit, 10) || hit.normal.y < .99f) continue;
            var area = new Bounds(hit.point + Vector3.up*1.52f, new Vector3(2.2f, 3, 2.2f));
            if (blocks.Any(b => b.Intersects(area)) ||
                waste.Any(w => Vector3.Distance(w.transform.position,hit.point) < 2)) continue;
            return hit.point + Vector3.up*(cc.height*.5f - cc.center.y + .005f);
        }
        throw new InvalidOperationException("No clear spawn found near the center of MainRoad.");
    }

    static void Apply(Scene city, GameObject player, MeshRenderer placeholder, Setup data,
        Vector3 spawn, bool addInventory)
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        try
        {
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[]{player,player.transform,placeholder},Action);
            player.name = "Player";
            player.transform.position = spawn;
            placeholder.enabled = false;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(data.prefab,city);
            Undo.RegisterCreatedObjectUndo(model,Action);
            Undo.SetTransformParent(model.transform,player.transform,Action);
            var animator = model.GetComponent<Animator>();
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[]{model,model.transform,animator},Action);
            model.name = Model;
            model.tag = data.tag;
            model.layer = data.layer;
            model.transform.SetLocalPositionAndRotation(data.position,data.rotation);
            model.transform.localScale = data.scale;
            animator.runtimeAnimatorController = data.controller;
            animator.avatar = data.avatar;
            animator.applyRootMotion = false;
            animator.enabled = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

            var script = Undo.AddComponent<PlayerAnimationController>(player);
            Undo.RegisterCompleteObjectUndo(script,Action);
            script.playerAnimator = animator;
            script.movementThreshold = data.threshold;
            script.rotationSpeed = data.turnSpeed;
            if (addInventory)
            {
                var manager = new GameObject("WasteInventoryManager");
                Undo.RegisterCreatedObjectUndo(manager,Action);
                Undo.AddComponent<WasteInventoryManager>(manager);
            }
            Require(model.activeInHierarchy && animator.avatar == data.avatar &&
                animator.runtimeAnimatorController == data.controller && script.playerAnimator == animator &&
                Find<WasteInventoryManager>(city).Length == 1 &&
                Find<CameraFollow>(city).Any(c => c.target == player.transform),
                "Transfer validation failed.");
            EditorSceneManager.MarkSceneDirty(city);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = player;
            Debug.Log("Player upgraded at " + spawn + ". Review and save PollutedCity before Play Mode.",player);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
