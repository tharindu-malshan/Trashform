using UnityEngine;
using System.Linq;

[DefaultExecutionOrder(180)]
public sealed partial class BoxDelivery : MonoBehaviour
{
    enum State { Collect, Fold, Deliver }
    State state;
    static readonly string[] shops={"Grocery","Bookshop","Clothing"};
    static readonly string[] goods={"produce","books","clothes"};
    readonly Transform[] fronts=new Transform[3], shutters=new Transform[3], displays=new Transform[3];
    readonly TextMesh[] signs=new TextMesh[3];
    Transform stack,bench,parcel;
    RebuildTruck truck;
    ParkRestoration park;
    PlayerAnimationController pose;
    float unlock=-1,won=-10;
    int total,paper;
    public int Finished {get;private set;}
    public bool Restored => Finished==3 && Time.time-won>=2;
    public bool Open {get;private set;}
    public bool Available => unlock>=0 && Time.time>=unlock;
    bool Active => Available && Finished<3;
    Vector3 Player => truck.driver.transform.position;
    public Vector3 MapTarget => Finished==3?bench.position: state==State.Collect?stack.position:state==State.Fold?bench.position:fronts[Finished].position+Vector3.back*1.8f;
    public string TargetName => Finished==3?"Complete": state==State.Collect?"Sheets":state==State.Fold?"Workbench":shops[Finished];
    float Distance => Vector3.ProjectOnPlane(MapTarget-Player,Vector3.up).magnitude;
    public bool Busy => Active && !truck.Driving && (state!=State.Collect || Distance<2);
    int Cost => (Finished+1)*total/3-Finished*total/3;

    public void Setup(CargoMission owner,ParkRestoration previous,Transform centre,Transform paperStack){
        park=previous;stack=paperStack;truck=GetComponent<RebuildTruck>();
        pose=truck.driver.GetComponent<PlayerAnimationController>();
        total=paper=owner.Quantity(WasteType.Paper);
        BuildWorld(centre);
    }

    public bool Use(){
        if(!Active || truck.Driving)return false;
        if(Open || Distance>2 || Mathf.Abs(Player.y-MapTarget.y)>2.2f)return Busy;
        if(state==State.Collect){
            paper-=Cost;CampaignSave.Changed();
            var sheets=stack.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("_Sheet")).OrderBy(r=>r.bounds.center.y).ToArray();
            for(int i=0;i<sheets.Length;i++)sheets[i].enabled=i*total<paper*sheets.Length;
            if(paper==0)stack.gameObject.SetActive(false);
            state=State.Fold;
            parcel=Model(null,"FlatPack",Vector3.zero,-.034f);
            MissionAudio.Play(MissionAudio.Cue.Pickup,.34f);
        }else if(state==State.Fold)EnterBench();
        else{
            var front=fronts[Finished];
            parcel.SetParent(front,false);
            parcel.localPosition=new Vector3(-1.1f,.24f,-1.48f);
            parcel.localRotation=Quaternion.identity;

            parcel=null;
            displays[Finished].gameObject.SetActive(true);
            signs[Finished].gameObject.SetActive(false);
            won=Time.time;
            Finished++;CampaignSave.Changed();
            state=State.Collect;
            MissionAudio.Play(MissionAudio.Cue.Success,.32f);
        }
        return true;
    }

    void LateUpdate(){
        if(!parcel || Open || Time.timeScale<=0)return;
        var root=truck.driver.transform;
        parcel.SetPositionAndRotation(root.TransformPoint(0,1.16f,.52f),root.rotation);
        if(pose)pose.PoseCargo(parcel.position,.31f,1,0,5);
    }

    void Update(){
        if(unlock<0 && park.Completed==5)unlock=Time.time+2;
        if(Open){
            if(Input.GetKeyDown(KeyCode.Escape)){LeaveBench();return;}
            Drag(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
        }
        if(Finished>0){
            var door=shutters[Finished-1];
            float t=Mathf.SmoothStep(0,1,(Time.time-won)/1.25f);
            door.localPosition=new Vector3(0,2.12f*t,-1.22f);
            door.localScale=new Vector3(1,1-t,1);
            if(t>=1)door.gameObject.SetActive(false);
        }
    }

    static readonly Color Mint=new Color32(87,239,186,255);
    static void Banner(string message,float y,float width){
        var r=new Rect((Screen.width-width)/2,y,width,40);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(6,27,43,245),0,9);
        GUI.Label(r,message,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=15,normal={textColor=Color.white}});
    }
    void OnGUI(){
        if(!Available)return;
        if(Finished==3){RebuildHud.Win(2,Time.time-won,2);return;}
        if(Open){BenchHud();return;}
        if(Time.timeScale<=0)return;
        RebuildHud.Card(2,Finished,3,$"Shops open     Paper {paper}/{total}");
        string task=state==State.Collect?$"Take {Cost} paper units for {shops[Finished]}":state==State.Fold?"Pack "+goods[Finished]:"Deliver to "+TargetName;
        Banner((truck.Driving?"Exit truck   /   ":Distance<=2?"[E]   ":"")+task+"    "+Distance.ToString("0")+" m",Screen.height-109,415);
        if(Time.time-won<2)Banner(shops[Finished-1]+" is open!",42,245);
    }
    void OnDestroy(){
        if(Open)LeaveBench();
        foreach(var m in palette.Values)Destroy(m);
        if(stage)Destroy(stage.gameObject);
    }
}

