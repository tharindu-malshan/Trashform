using System.Linq;
using UnityEngine;

public sealed class CabinetRepair : MonoBehaviour
{
    Transform model,hinge;
    Renderer[] parts;
    CameraFollow follow;
    Camera cam;
    StationRepair owner;
    Renderer[] hidden;
    Material led;
    Vector3 home;
    Quaternion rotation;
    float near,clock,oldTime;
    int index,step;
    bool closing,success,dragging;
    Vector3 dragStart;
    string[] sequence;
    string Action => sequence[step];
    public bool Ready => owner && !closing && clock>=1.15f;
    Renderer Part(string id)=>parts.First(r=>r.name==id);
    Vector3 Center(string id)=>Part(id).bounds.center;
    static readonly string[][] Jobs={
        new[]{"Main","Fault","Spare","Main"},
        new[]{"Main","Plug0","Plug1","Main"},
        new[]{"Main","Fault","Spare","Plug0","Plug1","Breaker","Main"}
    };

    public void Build(Transform pole,int number){
        index=number;
        sequence=Jobs[index];
        transform.position=pole.position+Vector3.up*1.45f+Vector3.back*.16f;
        model=Instantiate(Resources.Load<GameObject>("StreetCabinet"),transform).transform;
        parts=model.GetComponentsInChildren<Renderer>();
        model.localScale*=.64f/Part("Back").bounds.size.x;
        model.rotation=Quaternion.FromToRotation((Center("Door")-Center("Back")).normalized,Vector3.back)*model.rotation;
        model.position+=transform.position-Center("Back");
        hinge=new GameObject("Door pivot").transform;
        hinge.SetParent(transform);
        hinge.position=Center("Hinge")+Vector3.back*.02f;
        foreach(var r in parts.Where(r=>r.name.StartsWith("Door")))r.transform.SetParent(hinge,true);
        Style();
        led=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        led.color=new Color(1,.07f,.02f);
        Part("Indicator").sharedMaterial=led;
        if(index==1){
            Hide("Fault");
            Move("Spare",Center("Holder")+Vector3.back*.06f);
        }
        baseCable=Part("Cable0").transform.localScale.y;
        if(index==0){Seat(0);Seat(1);}
        if(index==2)Part("Breaker").transform.position+=Vector3.down*.06f;
    }

    Material finish;
    void Style(){
        finish=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        finish.SetFloat("_Smoothness",.34f);
        foreach(var r in parts){
            string n=r.name.Split('.')[0];
            string hex=n switch {
                "Main" or "DoorStripe"=>"FFAA15",
                "Breaker"=>"29E5AD",
                "Port0" or "Plug0" or "Cable0" or "Fault"=>"FF342A",
                "Port1" or "Plug1" or "Cable1"=>"159EFF",
                "Clip" or "Pin0" or "Pin1"=>"FF9950",
                "MainBase" or "BreakerBase" or "Spare" or "Bolt"=>"F5FAFF",
                "Header" or "Hole" or "Holder" or "MainSlot" or "BreakerSlot" or "DoorLatch"=>"101C28",
                "Plate" or "Door" or "FaultCap" or "SpareCap"=>"738BA1",
                _=>"294156"
            };
            ColorUtility.TryParseHtmlString("#"+hex,out var tint);
            r.sharedMaterial=finish;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",tint);
            r.SetPropertyBlock(props);
        }
        Part("Indicator").SetPropertyBlock(null);
        var tag=new GameObject("Service label").AddComponent<TextMesh>();
        tag.transform.SetParent(transform,false);
        tag.transform.localPosition=new Vector3(-.05f,.26f,-.081f);
        tag.anchor=TextAnchor.MiddleCenter;
        tag.fontSize=64;tag.characterSize=.006f;tag.fontStyle=FontStyle.Bold;
        tag.text="CITY GRID   /   SL–0"+(index+1);
    }
    void Hide(string id){
        foreach(var r in parts.Where(r=>r.name.StartsWith(id)))r.enabled=false;
    }
    void Move(string id,Vector3 to){
        var delta=to-Center(id);
        foreach(var r in parts.Where(r=>r.name.StartsWith(id)))r.transform.position+=delta;
        if(!id.StartsWith("Plug"))return;
        string suffix=id.Substring(4);
        Part("Pin"+suffix).transform.position+=delta;
        var cable=Part("Cable"+suffix);
        Vector3 bottom=transform.position+Vector3.right*(Center("Port"+suffix).x-transform.position.x)+Vector3.down*.336f+Vector3.back*.1f;
        var line=to-bottom;
        cable.transform.position=(to+bottom)*.5f;
        cable.transform.rotation=Quaternion.FromToRotation(Vector3.up,line);
        var scale=cable.transform.localScale;
        scale.y=line.magnitude/.152f*baseCable;
        cable.transform.localScale=scale;
    }
    float baseCable;
    void Seat(int i){
        Move("Plug"+i,Center("Port"+i)+Vector3.back*.066f);
        Part("Pin"+i).enabled=false;
    }
    public void Begin(StationRepair mission,RebuildTruck truck){
        owner=mission;
        MissionAudio.Play(MissionAudio.Cue.Latch,.42f);
        follow=truck.follow;
        cam=follow.GetComponent<Camera>();
        home=cam.transform.position;rotation=cam.transform.rotation;
        near=cam.nearClipPlane;cam.nearClipPlane=.025f;
        hidden=truck.driver.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        foreach(var r in hidden)r.enabled=false;
        follow.enabled=false;
        oldTime=Time.timeScale;Time.timeScale=0;
        closing=success=false;clock=0;
    }
    void Update(){
        if(!owner)return;
        clock+=Time.unscaledDeltaTime;
        float t=closing?1.15f-Mathf.Max(0,clock-(success ? .7f : 0)):clock;
        float zoom=Mathf.SmoothStep(0,1,t/.85f);
        float distance=.13f+.51f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(1,1/cam.aspect);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(home,transform.position+Vector3.back*distance,zoom),
            Quaternion.Slerp(rotation,Quaternion.identity,zoom));
        hinge.localRotation=Quaternion.Euler(0,Mathf.Sign(transform.position.x-hinge.position.x)*112*Mathf.SmoothStep(0,1,(t-.65f)/.5f),0);
        if(closing){if(t<=0)Finish();return;}
        if(!Ready)return;
        if(Input.GetKeyDown(KeyCode.Escape)){Exit();return;}
        Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
    }
    public void Exit(){
        if(!Ready)return;
        if(dragging)Move(Action,dragStart);
        dragging=false;closing=true;clock=0;
    }
    void Finish(){
        hinge.localRotation=Quaternion.identity;
        cam.transform.SetPositionAndRotation(home,rotation);
        cam.nearClipPlane=near;
        follow.enabled=true;
        foreach(var r in hidden)if(r)r.enabled=true;
        Time.timeScale=oldTime;
        var mission=owner;owner=null;
        MissionAudio.Play(MissionAudio.Cue.Latch,.39f);
        mission.EndRepair(success);
    }
    void OnDisable(){if(owner){success=false;Finish();}}
    void OnDestroy(){if(led)Destroy(led);if(finish)Destroy(finish);}

    string Destination=>Action=="Spare"?"Holder":Action=="Plug0"?"Port0":"Port1";
    public void Pointer(Vector2 point,bool down,bool up){
        if(!Ready)return;
        var ray=cam.ScreenPointToRay(point);
        var bounds=Part(Action).bounds;
        bounds.Expand(.024f);
        bool plug=Action.StartsWith("Plug");
        if(down && bounds.IntersectRay(ray)){
            if(plug || Action=="Spare"){dragging=true;dragStart=Center(Action);}
            else{
                if(Action=="Fault")Hide("Fault");
                else Part(Action).transform.position+=Vector3.up*(step==0?-.06f:.06f);
                Advance();
                return;
            }
        }
        if(!dragging)return;
        Vector3 target=Center(Destination);
        Vector3 pos=ray.GetPoint((dragStart.z-ray.origin.z)/ray.direction.z);
        pos.x=Mathf.Clamp(pos.x,transform.position.x-.26f,transform.position.x+.26f);
        pos.y=Mathf.Clamp(pos.y,transform.position.y-.27f,transform.position.y+.26f);
        Move(Action,pos);
        if(!up)return;
        dragging=false;
        if(Vector2.Distance(pos,target)>.065f){Move(Action,dragStart);return;}
        if(plug)Seat(Action=="Plug0"?0:1);
        else Move(Action,target+Vector3.back*.06f);
        Advance();
    }
    internal int CompletedSteps=>step;
    internal void RestoreSteps(int n){
        while(step<n && step<sequence.Length){
            switch(Action){
                case "Fault":Hide("Fault");break;
                case "Spare":Move("Spare",Center("Holder")+Vector3.back*.06f);break;
                case "Plug0":Seat(0);break;
                case "Plug1":Seat(1);break;
                default:Part(Action).transform.position+=Vector3.up*(step==0?-.06f:.06f);break;
            }
            step++;
        }
        if(step==sequence.Length)led.color=new Color(.05f,2,.53f);
    }
    void Advance(){
        if(Action=="Main" || Action=="Breaker"){MissionAudio.Play(MissionAudio.Cue.Switch,.55f);}
        else {MissionAudio.Play(MissionAudio.Cue.Latch,.46f);}
        if(++step<sequence.Length){CampaignSave.Changed();return;}
        MissionAudio.Play(MissionAudio.Cue.Power,.23f);
        led.color=new Color(.05f,2,.53f);
        success=closing=true;clock=0;
    }

    string Hint(){
        switch(Action){
            case "Main":return step==0?"Switch off the amber main switch":"Switch the amber main switch back on";
            case "Fault":return "Click the damaged red fuse to remove it";
            case "Spare":return "Drag the white fuse into the empty holder";
            case "Plug0":return "Drag the red plug to the red socket";
            case "Plug1":return "Drag the blue plug to the blue socket";
            default:return "Click the green breaker to reset it";
        }
    }
    void OnGUI(){
        if(!owner || (!Ready && !success))return;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};
        void Bar(float y,string text){
            var rect=new Rect(Screen.width*.5f-235,y,470,36);
            GUI.color=new Color(.02f,.08f,.13f,.96f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(rect,text,style);
        }
        if(success){Bar(12,"<color=#55F5B4>POWER RESTORED</color>");return;}
        Bar(12,$"<color=#55F5B4>STREETLIGHT  0{index+1}</color>      {step+1} / {sequence.Length}      [Esc] Leave");
        Bar(Screen.height-48,Hint());
        var pt=cam.WorldToScreenPoint(Center(dragging?Destination:Action));
        GUI.Label(new Rect(pt.x-20,Screen.height-pt.y-48,40,24),"<color=#FFDF65>▼</color>",style);
    }
}

