using UnityEngine;
using System.Linq;

public sealed partial class BenchRepair : MonoBehaviour
{
    enum Fault { Seat, Back, Leg }
    Fault fault;
    enum Phase { Remove, Fit, Bolts, Clamp }
    Phase phase;
    Renderer part;
    readonly Renderer[] broken=new Renderer[2], bolts=new Renderer[2];
    Vector3 front,anchor,home,eye,focus,rest,grab;
    Quaternion rotation,original,restRotation;
    Camera view;
    CameraFollow follow;
    Renderer[] hidden;
    System.Action<bool> callback;
    float clock,hold,oldTime;
    bool dragging,done;
    int removed,tight;
    public bool Open=>callback!=null;
    public string Job=>fault switch {Fault.Seat=>"Split seat",Fault.Back=>"Loose backrest",_=>"Broken leg"};
    public void Damage(int index){
        fault=(Fault)index;
        var pieces=GetComponentsInChildren<Renderer>();
        var seats=pieces.Where(r=>r.name.Contains("_Seat")).ToArray();
        var backs=pieces.Where(r=>r.name.Contains("_Back")&&!r.name.Contains("_Backrest")).ToArray();
        front=seats[0].bounds.center-backs[0].bounds.center;
        front.y=0;front.Normalize();
        float Depth(Renderer r)=>Vector3.Dot(front,r.bounds.center-transform.position);
        part=fault switch {
            Fault.Seat=>seats.OrderByDescending(Depth).ElementAt(1),
            Fault.Back=>backs.OrderByDescending(r=>r.bounds.center.y).First(),
            _=>pieces.Where(r=>r.name.Contains("_Foot")).OrderByDescending(Depth).First()
        };
        anchor=part.transform.position;
        original=part.transform.rotation;
        focus=part.bounds.center;
        if(fault==Fault.Back){
            phase=Phase.Fit;
            part.transform.RotateAround(focus+Vector3.left*.74f,Vector3.forward,-12);
            rest=part.transform.position;
            restRotation=part.transform.rotation;
            return;
        }
        bool seat=fault==Fault.Seat;
        for(int i=0;i<2;i++){
            var fragment=broken[i]=Instantiate(part,part.transform.parent);
            fragment.name="Fracture "+i;
            var scale=fragment.transform.localScale;
            if(seat)scale.x*=.46f;
            else if(Mathf.Abs(fragment.transform.up.y)>.9f)scale.y*=.42f;
            else scale.z*=.42f;
            fragment.transform.localScale=scale;
            fragment.transform.position+=seat?new Vector3((i==0?-1:1)*part.bounds.size.x*.266f,-.052f,0)
                :new Vector3(i==0?-.079f:0,(i==0?-1:1)*part.bounds.size.y*.27f,0);
            fragment.transform.Rotate(Vector3.forward,seat?(i==0?-7:7):(i==0?-39:7),Space.World);
        }
        part.enabled=false;
        rest=anchor+(seat?front*.41f+Vector3.down*.055f:Vector3.right*.48f+front*.14f);
        restRotation=original;
    }
    public void Begin(RebuildTruck truck,System.Action<bool> onExit){
        callback=onExit;
        follow=truck.follow;view=follow.GetComponent<Camera>();
        home=view.transform.position;rotation=view.transform.rotation;
        oldTime=Time.timeScale;Time.timeScale=0;
        follow.enabled=false;
        hidden=truck.driver.GetComponentsInChildren<Renderer>().Concat(FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Select(t=>t.GetComponent<Renderer>())).Where(r=>r.enabled).ToArray();
        foreach(var r in hidden)r.enabled=false;
        float distance=Mathf.Max(.78f,1.36f/view.aspect)/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
        var direction=front+Vector3.up*(fault==Fault.Seat?1.22f:fault==Fault.Back?.18f:.23f);
        if(fault==Fault.Leg)direction+=Vector3.right*.52f;
        eye=focus+direction.normalized*distance;
        clock=0;
    }
    void Update(){
        if(!Open)return;
        clock+=Time.unscaledDeltaTime;
        if(done){if(clock>.55f)Leave();return;}
        if(Input.GetKeyDown(KeyCode.Escape)){Leave();return;}
        if(clock<1){
            float blend=Mathf.SmoothStep(0,1,clock/.8f);
            view.transform.SetPositionAndRotation(Vector3.Lerp(home,eye,blend),Quaternion.Slerp(rotation,Quaternion.LookRotation(focus-eye),blend));
            return;
        }
        Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),Input.GetMouseButtonUp(0),Time.unscaledDeltaTime);
    }
    Vector2 ScreenPoint(Vector3 p)=>view.WorldToScreenPoint(p);
    void ResetDrag(){
        if(!dragging)return;
        dragging=false;
        part.transform.SetPositionAndRotation(rest,restRotation);
    }
    public void Leave(){
        if(!Open)return;
        ResetDrag();hold=0;
        if(view)view.transform.SetPositionAndRotation(home,rotation);
        if(follow)follow.enabled=true;
        foreach(var r in hidden)if(r)r.enabled=true;
        Time.timeScale=oldTime;
        var exit=callback;callback=null;exit(done);
    }
    void OnDisable()=>Leave();
    public void Pointer(Vector2 pixel,bool down,bool held,bool up,float dt){
        if(!Open||done||clock<.8f)return;
        var ray=view.ScreenPointToRay(pixel);
        bool Hit(Renderer r,float margin){
            var bounds=r.bounds;bounds.Expand(margin);
            return bounds.IntersectRay(ray);
        }
        if(phase==Phase.Remove){
            if(!down)return;
            foreach(var r in broken){
                if(!r.enabled||!Hit(r,.055f))continue;
                r.enabled=false;CampaignSave.Changed();
                MissionAudio.Play(MissionAudio.Cue.Knock,.36f);
                if(++removed==2){
                    part.transform.position=rest;
                    part.enabled=true;
                    phase=Phase.Fit;
                }
                break;
            }
            return;
        }
        if(phase==Phase.Fit){
            var plane=new Plane(view.transform.forward,focus);
            if(!plane.Raycast(ray,out var distance))return;
            var point=ray.GetPoint(distance);
            if(down&&Hit(part,.055f)){dragging=true;grab=point-rest;}
            if(!dragging)return;
            var delta=point-grab-rest;
            var movement=Vector3.ProjectOnPlane(anchor-rest,view.transform.forward);
            float progress=Mathf.Clamp01(Vector3.Dot(delta,movement)/movement.sqrMagnitude);
            part.transform.SetPositionAndRotation(Vector3.Lerp(rest,anchor,progress),Quaternion.Slerp(restRotation,original,progress));
            if(!up)return;
            if(progress<.76f||Vector3.Distance(delta,movement)>.23f){ResetDrag();return;}
            dragging=false;part.transform.SetPositionAndRotation(anchor,original);CampaignSave.Changed();
            MissionAudio.Play(MissionAudio.Cue.Knock,.46f);
            if(fault==Fault.Seat)Finish();
            else if(fault==Fault.Leg)phase=Phase.Clamp;
            else{
                FitBolts();
            }
            return;
        }
        if(phase==Phase.Clamp){
            hold=held&&Hit(part,.14f)?hold+dt:0;
            if(hold>=1.2f){MissionAudio.Play(MissionAudio.Cue.Latch,.48f);Finish();}
        }else if(down){
            foreach(var bolt in bolts){
                if(!bolt || !Hit(bolt,.09f))continue;
                Tint(bolt,new Color(.18f,.24f,.26f));
                bolt.transform.position-=front*.022f;
                bolts[System.Array.IndexOf(bolts,bolt)]=null;
                MissionAudio.Play(MissionAudio.Cue.Fasten,.27f);
                CampaignSave.Changed();if(++tight==2)Finish();
                break;
            }
        }
    }
    void FitBolts(){
                phase=Phase.Bolts;
                for(int i=0;i<2;i++){
                    var bolt=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bolt.GetComponent<Collider>().enabled=false;
                    bolt.transform.position=focus+Vector3.right*(i==0?-.74f:.74f)+front*.046f;
                    bolt.transform.rotation=Quaternion.FromToRotation(Vector3.up,front);
                    bolt.transform.localScale=new Vector3(.085f,.025f,.085f);
                    bolt.transform.SetParent(transform,true);
                    bolts[i]=bolt.GetComponent<Renderer>();
                    bolts[i].sharedMaterial=part.sharedMaterial;
                    Tint(bolts[i],new Color(1,.59f,.05f));
                }
    }
    static void Tint(Renderer r,Color c){
        var props=new MaterialPropertyBlock();
        props.SetColor("_BaseColor",c);r.SetPropertyBlock(props);
    }
    void Finish(){done=true;clock=0;}
    void OnGUI(){
        if(!Open||(!done&&clock<.8f))return;
        var style=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        void Bar(Rect rect,string message,Color color){
            var before=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=before;
            GUI.Label(rect,message,style);
        }
        var navy=new Color(.015f,.07f,.12f,.96f);
        float x=Screen.width*.5f;
        Bar(new Rect(x-194,15,388,40),done?"<color=#57EFBA>BENCH REPAIRED</color>":$"<color=#57EFBA>{Job.ToUpperInvariant()}</color>     [Esc] Leave",navy);
        if(done)return;
        string hint=phase switch {
            Phase.Remove=>$"Click the broken pieces to remove them    {removed}/2",
            Phase.Fit=>fault==Fault.Back?"Drag the loose backrest up until it sits level":fault==Fault.Leg?"Drag the new leg under the support":"Drag the replacement plank into the gap",
            Phase.Bolts=>$"Click the amber bolts to tighten them    {tight}/2",
            _=>"Hold left click on the new leg to secure it"
        };
        Bar(new Rect(x-228,Screen.height-60,456,40),hint,navy);
        if(hold>0)Bar(new Rect(x-228,Screen.height-22,456*hold/1.2f,5),"",Color.cyan);
        void Mark(Vector3 p){
            var pt=ScreenPoint(p);
            GUI.Label(new Rect(pt.x-15,Screen.height-pt.y-33,30,24),"<color=#FFE269>▼</color>",style);
        }
        if(phase==Phase.Remove){foreach(var r in broken)if(r.enabled)Mark(r.bounds.center);}
        else if(phase==Phase.Fit)Mark(dragging?focus:part.bounds.center);
    }
}
