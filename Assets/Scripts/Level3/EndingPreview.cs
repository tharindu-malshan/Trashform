#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// One-shot Play Mode entry. Keep the user's current scene and normal Play button intact.
[InitializeOnLoad]
public static class EndingPreview
{
    public const string Menu="TRASHFORM/Test Ending - Plant 5 Trees";
    const string Scene="Assets/Scenes/Level3_Rebuild/Level3_Rebuild.unity";
    const string Request="Trashform.EndingPreview.Request";
    const string Previous="Trashform.EndingPreview.Previous";

    static EndingPreview(){
        EditorApplication.playModeStateChanged+=state=>{
            if(state!=PlayModeStateChange.EnteredPlayMode && state!=PlayModeStateChange.EnteredEditMode)return;
            if(SessionState.GetBool(Request,false)){
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Previous,""));
                SessionState.EraseBool(Request);
                SessionState.EraseString(Previous);
            }
        };
    }
    [MenuItem(Menu,true)]
    static bool Available()=>!EditorApplication.isPlayingOrWillChangePlaymode;
    [MenuItem(Menu)]
    public static void Play(){
        if(!Available())return;
        var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene);
        if(!scene){Debug.LogError("Level 3 scene missing");return;}
        SessionState.SetString(Previous,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)??"");
        SessionState.SetBool(Request,true);
        EditorSceneManager.playModeStartScene=scene;
        EditorApplication.EnterPlaymode();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Prepare(){
        if(SessionState.GetBool(Request,false))CampaignSave.BeginEndingPreview();
    }
}

public static partial class CampaignSave
{
    public static bool PreviewingEnding { get; private set; }
    internal static void BeginEndingPreview(){
        PreviewingEnding=true;
        IsReplay=true;
        run=new Checkpoint{level=3,counts=new[]{5,10,5,5},results=new Summary{
            city=true,collected=25,drains=3,dogs=2,streets=3,factory=true,recycled=25,machines=4,pallets=4
        }};
        CargoMission.Dispatch(run.counts);
    }
}

public sealed partial class CargoMission
{
    Snapshot EndingStart(){
        var pose=new SavedPose(truck.driver.transform);
        var can=GameObject.Find("WateringCan").transform.position;
        pose.position=new Vector3(can.x+1.6f,pose.position.y,can.z-.3f);
        pose.rotation=Quaternion.LookRotation(Vector3.left);
        return new Snapshot{
            player=pose,vehicle=new SavedPose(transform),
            rebuild=new RebuildData{
                loaded=new[]{true,true,true,true},delivered=new[]{true,true,true,true},
                carrying=-1,activeSite=-1,park=new[]{4,4,4,4,4},benches=new int[5],
                boxes=3,metal=true,phase=2,lights=3,cabinets=new[]{4,4,7},
                glass=true,windows=5,water=new[]{-1f,-1f,-1f,-1f,-1f}
            }
        };
    }
}
#endif
