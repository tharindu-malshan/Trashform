using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

internal static partial class CityRedesign
{
    const string PathName = "Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity";
    const string Menu = "TRASHFORM/City Redesign/";
    const string Label = "Polluted City redesign";
    const float Grade = .1f;
    static readonly V X = V.right, U = V.up, Z = V.forward;
    static readonly int[] Streets = { -32, 0, 32 };

    [MenuItem(Menu+"0 - Check and back up")] static void Check() => Run(0);
    [MenuItem(Menu+"1 - Stage streets or start rebuild")] static void Roads() => Run(1);
    [MenuItem(Menu+"2 - Stage buildings and park")] static void Blocks() => Run(2);
    [MenuItem(Menu+"3 - Stage weathering and pollution")] static void Finish() => Run(3);
    [MenuItem(Menu+"4 - Review and activate")] static void Activate() => Run(4);
    [MenuItem(Menu+"5 - Restore original")] static void Restore() => Run(5);

    static void Need(bool ok, string why)
    {
        if(!ok) throw new InvalidOperationException(why);
    }

    static string Digest(string file)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(file);
        return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }

    static void Backup()
    {
        string id = Digest(PathName);
        string dir = "Backups/Level1_PollutedCity";
        Directory.CreateDirectory(dir);
        string copy = dir + "/Level1_PollutedCity-" + id.Substring(0,12) + ".unity";
        if(!File.Exists(copy)) File.Copy(PathName,copy,false);
        Need(Digest(copy)==id,"Backup verification failed.");
        Debug.Log("Verified scene backup: "+Path.GetFullPath(copy));
    }

    static GameObject Child(string name,Transform parent=null)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go,Label);
        if(parent) Undo.SetTransformParent(go.transform,parent,Label);
        return go;
    }

    static T Add<T>(GameObject go) where T:Component
    {
        var component = Undo.AddComponent<T>(go);
        Undo.RegisterCompleteObjectUndo(component,Label);
        return component;
    }

    static void Active(GameObject go,bool on)
    {
        Undo.RegisterCompleteObjectUndo(go,Label);
        go.SetActive(on);
    }

    static void Run(int step)
    {
        var scene = SceneManager.GetActiveScene();
        int group = -1;
        try
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !PrefabStageUtility.GetCurrentPrefabStage() && SceneManager.sceneCount==1 && scene.path==PathName,
                "In Edit Mode, open only "+PathName+" outside Prefab Mode.");
            var roots = scene.GetRootGameObjects();
            var versions = roots.SelectMany(g=>g.GetComponentsInChildren<CityRedesignState>(true))
                .OrderByDescending(s=>s.revision).ToArray();
            var state = versions.FirstOrDefault();
            Need(versions.Count(s=>s.applied) <= 1 && !versions.Skip(1).Any(s=>s.applied),
                "Multiple district versions are active. Check scene history.");
            if(step==5)
            {
                Need(state && state.applied,"No active redesign to restore.");
            }
            else
            {
                Need(!state || !state.applied || step==0,"Restore the original before rebuilding.");
                if(step==1 || step==0)
                {
                    Need(!scene.isDirty,"Save the current scene first so the backup includes your edits.");
                    Backup();
                }
                if(step==1 && state)
                {
                    Need(!state.transform.parent.gameObject.activeSelf,"An earlier district is still visible.");
                    if(!EditorUtility.DisplayDialog(Label,"Stage another version? The earlier inactive version stays in the scene. To avoid extra scene data, use Undo for recent phases.","Stage new version","Cancel")) return;
                }
                if(step>=2) Need(state && state.phase==step-1 && !state.transform.parent.gameObject.activeSelf,
                    "Run the preceding stage first. Leave the staged root inactive.");
            }
            var player = roots.Single(g=>g.name=="Player");
            var cam = roots.Single(g=>g.name=="Main Camera");
            var score = roots.Single(g=>g.name=="GameManager").GetComponent<WasteScoreManager>();
            var sun = roots.Single(g=>g.name=="Directional Light").GetComponent<Light>();
            var old = roots.Single(g=>g.name=="CityEnvironment");
            var decor = roots.Single(g=>g.name=="Level1_PollutionDecor");
            var anim = player.GetComponent<PlayerAnimationController>();
            var cc = player.GetComponent<CharacterController>();
            Need(cam.GetComponent<CameraFollow>().target==player.transform && cc && cc.stepOffset>=.12f &&
                anim && anim.playerAnimator && anim.playerAnimator.runtimeAnimatorController &&
                player.GetComponent<PlayerMovement>() && score && score.wasteParent && score.wasteScoreText &&
                score.levelCompletePanel && roots.Any(g=>g.GetComponent<WasteInventoryManager>()) && sun,
                "Missing gameplay references or insufficient step height.");
            var pickups = score.wasteParent.Cast<Transform>().ToArray();
            Need(pickups.Length>0 && pickups.All(t=>t.GetComponentInChildren<WasteCollector>(true)),
                "Unexpected children under WasteObjects. Review scoring first.");
            if(step==0)
            {
                Debug.Log($"Checked Player, camera, score, inventory and {pickups.Length} pickups. Current stage: {(state?state.phase:0)}.");
                return;
            }
            V[] planned = null;
            if(step==4)
            {
                Need(old.activeSelf && !old.GetComponentsInChildren<MonoBehaviour>(true).Any(b=>b is WasteCollector ||
                    b is PlayerMovement || b is LevelTransitionManager || b is WasteScoreManager || b is WasteInventoryManager),
                    "Original environment is disabled or contains gameplay dependencies.");
                Need(Mathf.Abs(player.transform.position.x)<2 && Mathf.Abs(player.transform.position.z)<2 &&
                    Mathf.Abs(player.transform.position.y-Grade)<.15f,"Review Player spawn before switching.");
                planned = Plan(pickups);
                int changed = pickups.Where((p,i)=>V.Distance(p.position,planned[i])>.001f).Count();
                if(!EditorUtility.DisplayDialog("Approve environment replacement?",
                    $"Disable CityEnvironment and Level1_PollutionDecor, activate the new district, adjust light and fog, and reposition {changed} of {pickups.Length} pickups? Original objects remain in the scene. No automatic save.",
                    "Approve and activate","Cancel")) return;
            }
            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Label);
            if(step==1)
            {
                int revision = state ? state.revision+1 : 1;
                var district = Child("Polluted District "+revision);
                Active(district,false);
                var marker = Child("Restore data",district.transform);
                marker.tag="EditorOnly";
                state = Add<CityRedesignState>(marker);
                state.revision=revision;
            }
            Undo.RegisterCompleteObjectUndo(state,Label);
            Transform root = state.transform.parent;
            if(step<=3)
            {
                var part = Child(new[]{"","Streets","Neighbourhood","Pollution"}[step],root).transform;
                var painter = new Painter(part,state.revision);
                if(step==1) painter.Streetscape();
                if(step==2) painter.Neighbourhood(cam.transform,player.transform);
                if(step==3) painter.Weathering();
                painter.Flush();
                state.phase=step;
            }
            else
            {
                var settings = typeof(RenderSettings).GetMethod("GetRenderSettings",
                    BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)?.Invoke(null,null) as Object;
                Need(settings,"Cannot register fog for Undo.");
                Undo.RegisterCompleteObjectUndo(new Object[]{settings,sun,sun.transform},Label);
                if(step==4)
                {
                    state.environment=old; state.decor=decor;
                    state.environmentActive=old.activeSelf; state.decorActive=decor.activeSelf;
                    state.sun=sun; state.rotation=sun.transform.rotation; state.sunlight=sun.color;
                    state.intensity=sun.intensity; state.shadows=sun.shadows; state.shadowStrength=sun.shadowStrength;
                    state.fog=RenderSettings.fog; state.fogMode=RenderSettings.fogMode;
                    state.haze=RenderSettings.fogColor; state.density=RenderSettings.fogDensity;
                    state.pickups=pickups; state.positions=pickups.Select(p=>p.position).ToArray();
                }
                Need(state.environment==old && state.decor==decor && state.sun==sun &&
                    state.pickups.All(t=>t && t.parent==score.wasteParent),"Restore links changed. Use the verified backup.");
                bool on=step==4;
                Active(old,!on && state.environmentActive);
                Active(decor,!on && state.decorActive);
                Active(root.gameObject,on);
                for(int i=0;i<state.pickups.Length;i++)
                {
                    Transform t=state.pickups[i];
                    var p=on?planned[i]:state.positions[i];
                    if(t.position==p) continue;
                    Undo.RecordObject(t,Label);
                    t.position=p;
                    if(PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                sun.transform.rotation=on?Quaternion.Euler(34,-38,0):state.rotation;
                sun.color=on?new Color(1,.867f,.689f):state.sunlight;
                sun.intensity=on?1.12f:state.intensity;
                sun.shadowStrength=on?.79f:state.shadowStrength;
                sun.shadows=on?LightShadows.Soft:state.shadows;
                RenderSettings.fog=on || state.fog;
                RenderSettings.fogMode=on?FogMode.ExponentialSquared:state.fogMode;
                RenderSettings.fogDensity=on?.014f:state.density;
                RenderSettings.fogColor=on?new Color(.57f,.60f,.57f):state.haze;
                state.applied=on;
            }
            EditorUtility.SetDirty(state);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Debug.Log($"District phase {step} complete. No automatic save.", root);
        }
        catch(Exception ex)
        {
            if(group>=0) Undo.RevertAllDownToGroup(group);
            Debug.LogException(ex);
        }
    }

    // Keep accessible road pickups; use the nearest clear lane slot for the others.
    static V[] Plan(Transform[] items)
    {
        var slots = new List<V>();
        foreach(int road in Streets)
        for(int i=-33;i<=33;i+=3)
        foreach(float lane in new[]{-2.1f,2.1f})
        {
            slots.Add(new V(road+lane,0,i));
            slots.Add(new V(i,0,road+lane));
        }
        var used=new List<V>();
        var result=new V[items.Length];
        bool Clear(V p)=>p.sqrMagnitude>12 && used.All(q=>(p-q).sqrMagnitude>5.76f);
        for(int i=0;i<items.Length;i++)
        {
            var t=items[i];
            V p=t.position; p.y=0;
            bool inLane=Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))<34.5f &&
                Streets.Any(r=>Mathf.Min(Mathf.Abs(p.x-r),Mathf.Abs(p.z-r))<2.65f);
            if(!inLane || !Clear(p)) p=slots.Where(Clear).OrderBy(q=>(q-p).sqrMagnitude).First();
            used.Add(p);
            var meshes=t.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r is MeshRenderer).ToArray();
            Need(meshes.Length>0,"No visible pickup mesh on "+t.name);
            p.y=t.position.y+Grade+.035f-meshes.Min(r=>r.bounds.min.y);
            result[i]=p;
        }
        return result;
    }
}
