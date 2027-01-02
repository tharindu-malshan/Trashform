using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public struct SavedPose
{
    public Vector3 position;
    public Quaternion rotation;
    public SavedPose(Transform t){position=t.position;rotation=t.rotation;}
    public void Apply(Transform t){
        var controller=t.GetComponent<CharacterController>();
        bool enabled=controller && controller.enabled;
        if(enabled)controller.enabled=false;
        t.SetPositionAndRotation(position,rotation);
        if(enabled)controller.enabled=true;
    }
}

[System.Serializable]
public class Snapshot
{
    public SavedPose player,vehicle;
    public bool driving;
    public CleanupData city;
    public RecyclingData yard;
    public RebuildData rebuild;
    internal bool Matches(int level){
        if(level==1)return city?.collected?.Length==25 && city.litter?.Length==3 &&
            city.loops?.Length==2 && city.masks?.Length==3;
        if(level==2)return yard?.items?.Length==25 && yard.time>0 &&
            (!yard.unlocked || (yard.cycles?.Length==4 && yard.bolts?.Length==4 && yard.fault>=0 && yard.fault<4)) &&
            (!yard.delivery || yard.pallets?.Length==4);
        if(rebuild?.loaded?.Length!=4 || rebuild.delivered?.Length!=4)return false;
        return System.Array.IndexOf(rebuild.delivered,false)>=0 ||
            (rebuild.park?.Length==5 && rebuild.benches?.Length==5 &&
             rebuild.cabinets?.Length==3 && rebuild.water?.Length==5);
    }
}

public static partial class CampaignSave
{
    static Snapshot pending;
    static bool dirty;
    static float toast;
    static string message;
    public static string Notice => Time.unscaledTime<toast?message:null;
    public static bool HasProgress => Read()?.hasState==true;
    static int SceneLevel => SceneManager.GetActiveScene().name switch {
        "Level1_PollutedCity"=>1,"Level2_Recycle"=>2,"Level3_Rebuild"=>3,_=>0
    };
    public static Snapshot Take(int level){
        if(run==null || run.level!=level)return null;
        var data=pending;pending=null;return data;
    }
    public static void Changed(){if(run!=null && pending==null && run.level==SceneLevel)dirty=true;}
    public static void Flush(){if(dirty)Save(false);}
    public static void Manual()=>Save(true);
    static void Notify(string text){message=text;toast=Time.unscaledTime+2;}
    static void Save(bool manual){
        if(IsReplay)return;
        int level=SceneLevel;
        if(!manual && (run==null || run.level!=level)){dirty=false;return;}
        if(pending!=null || level==0){if(manual)Notify("Loading...");return;}
        var data=new Snapshot();
        bool ok=level switch{
            1=>Object.FindAnyObjectByType<WasteScoreManager>().Capture(data),
            2=>Object.FindAnyObjectByType<WasteSortingManager>().Capture(data),
            3=>Object.FindAnyObjectByType<CargoMission>().Capture(data),
            _=>false
        };
        if(!ok){if(manual)Notify("Finish the action first");return;}
        if(run==null || run.level!=level){
            // Standalone editor scene tests have no incoming campaign inventory.
            run=new Checkpoint{level=level,counts=level==2?new[]{5,5,5,5,5}:level==3?new[]{5,10,5,5}:null};
        }
        run.completed=false;
        run.hasState=true;run.state=data;
        Write(run);
        Notify(manual?"Game saved":"Progress saved");
    }
    public static void Restart(){
        if(run==null || run.level!=SceneLevel)return;
        pending=null;run.hasState=false;run.state=null;Write(run);
    }
}
