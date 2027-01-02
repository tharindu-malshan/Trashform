using UnityEngine;
using System.Linq;

public sealed partial class StationRepair : MonoBehaviour
{
    RebuildTruck truck;
    BoxDelivery previous;
    Transform stock;
    Transform[] fixtures;
    int phase;
    readonly CabinetRepair[] panels=new CabinetRepair[3];
    bool collected;
    float finishedAt;
    Material glow;
    public int Metal {get;private set;}
    public int Lights {get;private set;}
    public bool Open {get;private set;}
    public bool Complete => Lights==3;
    public bool Restored => Complete && Time.time-finishedAt>=5;
    bool Available => previous && previous.Restored && !Complete;
    Transform Target => collected ? fixtures[phase<2?0:Lights+1] : stock;
    public Vector3 MapTarget => Target.position;
    Vector3 Offset {
        get {
            var delta=Target.position-(truck.Driving?truck.transform:truck.driver.transform).position;
            delta.y=0;
            return delta;
        }
    }
    bool CloseEnough => Offset.magnitude < (collected && phase<2 ? 3.4f : 2.4f);
    public bool Busy => Open || (Available && !truck.Driving && CloseEnough);

    public void Setup(RebuildTruck vehicle,BoxDelivery boxes,Transform metal,int count)
    {
        truck=vehicle;
        previous=boxes;
        stock=metal;
        Metal=count;
        var street=GameObject.Find("04   Street furniture").transform.Cast<Transform>().ToArray();
        var shelter=street.First(t=>t.name=="BusStop" && t.position.x<0);
        fixtures=street.Where(t=>t.name=="Streetlight" && t.position.x<0)
            .OrderBy(t=>Vector3.Distance(t.position,shelter.position)).Take(3)
            .OrderBy(t=>t.position.z>0).ThenBy(t=>t.position.x)
            .Prepend(shelter).ToArray();
        // Retain the foundations and their solid footprints throughout construction.
        foreach(var fixture in fixtures)
            foreach(var r in fixture.GetComponentsInChildren<Renderer>())
                r.enabled=fixture!=shelter || r.name.Contains("_Base");
        for(int i=0;i<3;i++){
            var obj=new GameObject("Streetlight cabinet "+(i+1));
            obj.transform.SetParent(fixtures[i+1],true);
            panels[i]=obj.AddComponent<CabinetRepair>();
            panels[i].Build(fixtures[i+1],i);
        }
    }

    public bool Use()
    {
        if(!Busy)return false;
        if(Open)return true;
        if(!collected){
            if(Metal<5)return false;
            collected=true;CampaignSave.Changed();
            stock.gameObject.SetActive(false);
            MissionAudio.Play(MissionAudio.Cue.Pickup,.32f);
        }else if(phase<2){
            foreach(var r in Target.GetComponentsInChildren<Renderer>())
                if(phase==1 || r.name.Contains("_Post") || r.name.Contains("_Back") || r.name.Contains("_Leg"))
                    r.enabled=true;
            phase++;CampaignSave.Changed();
            MissionAudio.Play(MissionAudio.Cue.Knock,.38f);
            Metal--;
        }else{
            Open=true;
            panels[Lights].Begin(this,truck);
        }
        return true;
    }

    public void EndRepair(bool success){
        Open=false;
        if(!success || Complete)return;
        var pole=Target;
        var source=pole.position+Vector3.up*4;
        if(!glow)glow=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(3,2.55f,1.4f)};
        foreach(var r in pole.GetComponentsInChildren<Renderer>()){
            r.enabled=true;
            if(r.name.Contains("_LED")){r.sharedMaterial=glow;source=r.bounds.center;}
        }
        var lamp=new GameObject("Station light").AddComponent<Light>();
        lamp.transform.SetParent(pole);
        lamp.transform.position=source+Vector3.down*.24f;
        lamp.type=LightType.Point;
        lamp.color=new Color(1,.84f,.54f);
        lamp.range=8;
        lamp.intensity=12;
        Metal--;
        Lights++;CampaignSave.Changed();
        if(Complete){finishedAt=Time.time;MissionAudio.Play(MissionAudio.Cue.Success,.26f);}
    }
    void OnDestroy(){if(glow)Destroy(glow);}

    static readonly Color Navy=new Color(.025f,.085f,.14f,.96f);
    static void Panel(Rect rect,Color color,string text=""){
        var old=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=old;
        if(text.Length>0)GUI.Label(rect,text,new GUIStyle(GUI.skin.label){
            alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=Color.white}});
    }
    void OnGUI(){
        if(Complete){RebuildHud.Win(3,Time.time-finishedAt,5);return;}
        if(!Available || Open)return;
        RebuildHud.Card(3,phase+Lights,5,$"Shelter {phase}/2    Lights {Lights}/3    Metal {Metal}");
        string action=!collected?"Collect metal kit":phase==0?"Fit shelter frame":phase==1?"Install roof and seats":"Repair streetlight "+(Lights+1);
        var d=Offset;
        string way=(d.z>1?"N":d.z< -1?"S":"")+(d.x>1?"E":d.x< -1?"W":"");
        string hint=CloseEnough?(truck.Driving?"Exit the truck":"[E]  "+action):$"{action}    {way}    {d.magnitude:0} m";
        Panel(new Rect(Screen.width/2-185,Screen.height-106,370,38),Navy,hint);
        var pt=truck.follow.GetComponent<Camera>().WorldToScreenPoint(Target.position+Vector3.up*2.9f);
        if(pt.z>0 && pt.y>155 && pt.y<Screen.height-30 && pt.x>95 && pt.x<Screen.width-95)
            Panel(new Rect(pt.x-95,Screen.height-pt.y-17,190,34),Navy,action);
    }
}

