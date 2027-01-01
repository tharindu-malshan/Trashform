using UnityEngine;
using System.Collections.Generic;

public sealed partial class AnimalRescue : MonoBehaviour
{
    [System.Serializable]
    public class Pet {
        public Transform dog,head,tail;
        public Transform[] legs,loops;
        [System.NonSerialized] public int cut;
        [System.NonSerialized] public Quaternion face,wag;
        [System.NonSerialized] public Quaternion[] stance;
        [System.NonSerialized] public Vector3 start;
    }
    public Pet[] pets;
    public Transform scissors,left,right;
    public int Saved {get;private set;}
    public bool Complete=>Saved==pets.Length;
    readonly List<Renderer> hidden=new();
    WasteScoreManager score;
    EcoHUD hud;
    CharacterController player;
    Camera cam;
    CameraFollow follow;
    Vector3 eye;
    Quaternion aim,bladeA,bladeB;
    float fov,clock,range;
    bool following;
    Pet near,active;
    enum Phase { Waiting, Cutting, Running }
    Phase phase;
    Transform target;
    static readonly Color Mint=new Color32(87,239,186,255);

    public void Setup(WasteScoreManager manager,EcoHUD overlay){
        score=manager;hud=overlay;
        player=FindFirstObjectByType<CharacterController>();
        cam=Camera.main;follow=cam.GetComponent<CameraFollow>();
        bladeA=left.localRotation;bladeB=right.localRotation;
        scissors.gameObject.SetActive(false);
        foreach(var p in pets){
            p.face=p.head.localRotation;p.wag=p.tail.localRotation;
            p.stance=System.Array.ConvertAll(p.legs,t=>t.localRotation);
            p.start=p.dog.position;
        }
    }
    static void Pose(Pet p,float t,bool running){
        p.tail.localRotation=Quaternion.Euler(0,Mathf.Sin(t*(running?19:5))*(running?34:10),0)*p.wag;
        p.head.localRotation=Quaternion.Euler(0,Mathf.Sin(t*2)*6,running?0:-7+Mathf.Sin(t*3)*3)*p.face;
    }
    void Update(){
        if(active!=null){Rescue();return;}
        if(Time.timeScale<=0 || Complete)return;
        near=null;range=float.MaxValue;
        foreach(var p in pets){
            if(!p.dog.gameObject.activeSelf)continue;
            Pose(p,Time.time,false);
            float d=Vector3.Distance(p.dog.position,player.transform.position);
            if(d<range){range=d;near=p;}
        }
        if(near==null)return;
        CityAudio.Live?.Dog(range);
        var v=near.dog.position-player.transform.position;
        string dir=(Mathf.Abs(v.z)>1?(v.z>0?"N":"S"):"")+(Mathf.Abs(v.x)>1?(v.x>0?"E":"W"):"");
        hud.PetStatus(Saved,range<=2.5f?"[E]   Help "+near.dog.name:$"{near.dog.name}     {dir}    {range:0} m",false);
        if(Input.GetKeyDown(KeyCode.E))Enter();
    }
    void Enter(){
        if(near==null || range>2.5f || Time.timeScale<=0)return;
        active=near;clock=0;phase=Phase.Waiting;
        eye=cam.transform.position;aim=cam.transform.rotation;fov=cam.fieldOfView;
        following=follow.enabled;follow.enabled=false;
        foreach(var r in player.GetComponentsInChildren<Renderer>()){
            if(r.forceRenderingOff)continue;
            hidden.Add(r);r.forceRenderingOff=true;
        }
        Time.timeScale=0;hud.PetStatus(Saved,"",true);
        scissors.gameObject.SetActive(true);
        cam.fieldOfView=38;
        var focus=active.start+Vector3.up*.57f;
        cam.transform.position=focus+new Vector3(.43f,.53f,-2.34f)*Mathf.Max(1,1.24f/cam.aspect);
        cam.transform.LookAt(focus);
    }
    Vector3 Seam(Transform ring)=>ring.position+Vector3.back*.22f;
    Vector2 Marker(Transform ring)=>cam.WorldToScreenPoint(Seam(ring));
    void Cut(Vector2 mouse){
        if(phase!=Phase.Waiting || active==null)return;
        float limit=Mathf.Clamp(Screen.height*.036f,15,32);
        foreach(var loop in active.loops){
            if(!loop.gameObject.activeSelf || Vector2.Distance(mouse,Marker(loop))>limit)continue;
            CityAudio.Live?.Play("Level1/Snip",.42f);
            target=loop;phase=Phase.Cutting;clock=0;return;
        }
    }
    Vector2 ToolPointer(){
        if(phase==Phase.Cutting)return Marker(target);
        Vector2 mouse=Input.mousePosition;
        if(mouse.x<16 || mouse.y<65 || mouse.x>Screen.width-16 || mouse.y>Screen.height-50)
            foreach(var loop in active.loops)if(loop.gameObject.activeSelf)return Marker(loop);
        return mouse;
    }
    void Rescue(){
        clock+=Time.unscaledDeltaTime;
        if(phase==Phase.Running){
            float t=clock;
            float stride=t*16;
            active.dog.position=active.start+Vector3.right*(2.6f*t*t)+Vector3.up*(.055f*Mathf.Abs(Mathf.Sin(stride)));
            for(int i=0;i<4;i++){
                float a=Mathf.Sin(stride)*(i==0||i==3?32:-32);
                active.legs[i].localRotation=Quaternion.Euler(0,0,a)*active.stance[i];
            }
            Pose(active,t,true);
            cam.transform.position=Vector3.Lerp(cam.transform.position,eye,Time.unscaledDeltaTime*2.8f);
            cam.transform.LookAt(Vector3.Lerp(active.dog.position+Vector3.up*.55f,player.transform.position+Vector3.up*1.5f,Mathf.SmoothStep(0,1,t/1.65f)));
            if(t>=1.85f){
                active.dog.gameObject.SetActive(false);
                Saved++;if(Saved==2)Achievements.Award(Badge.AnimalHero);CampaignSave.Changed();CityAudio.Live?.Success();Leave();score.CheckCompletion();
            }
            return;
        }
        Pose(active,Time.unscaledTime,false);
        if(phase==Phase.Waiting){
            if(Input.GetKeyDown(KeyCode.Escape)){Leave();return;}
            if(Input.GetMouseButtonDown(0))Cut(Input.mousePosition);
        }
        Vector2 pointer=ToolPointer();
        var ray=cam.ScreenPointToRay(pointer);
        var plane=new Plane(Vector3.back,active.start+Vector3.back*.31f);
        if(plane.Raycast(ray,out float depth))scissors.position=ray.GetPoint(depth)+Vector3.down*.084f;
        float close=phase==Phase.Cutting?Mathf.Sin(Mathf.PI*Mathf.Clamp01(clock/.36f)):0;
        var shut=Quaternion.Slerp(bladeA,bladeB,.5f);
        left.localRotation=Quaternion.Slerp(bladeA,shut,close);
        right.localRotation=Quaternion.Slerp(bladeB,shut,close);
        if(phase!=Phase.Cutting)return;
        if(clock>.18f)target.position+=Vector3.down*Time.unscaledDeltaTime*2.1f;
        if(clock<.4f)return;
        target.gameObject.SetActive(false);active.cut++;CampaignSave.Changed();CityAudio.Live?.Play("Level3/Latch",.17f);
        phase=Phase.Waiting;clock=0;
        if(active.cut==active.loops.Length){
            CityAudio.Live?.FreeDog();
            phase=Phase.Running;scissors.gameObject.SetActive(false);
        }
    }
    void Leave(){
        scissors.gameObject.SetActive(false);
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        hidden.Clear();
        cam.transform.SetPositionAndRotation(eye,aim);cam.fieldOfView=fov;
        follow.enabled=following;Time.timeScale=1;
        active=near=null;
        hud.PetStatus(Saved,Complete?"Both dogs are safe":"",false);
    }
    void OnDestroy(){if(active!=null)Time.timeScale=1;}
    static void Tag(float x,float y,float width,string message){
        var r=new Rect(x-width/2,y,width,36);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(6,27,43,246),0,10);
        GUI.Label(r,message,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=15,normal={textColor=Mint}});
    }
    void OnGUI(){
        if(active==null){
            if(Time.timeScale<=0 || near==null || range>12)return;
            var p=cam.WorldToScreenPoint(near.dog.position+Vector3.up*1.6f);
            if(p.z>0 && p.x>94 && p.x<Screen.width-94 && p.y>70 && p.y<Screen.height-50)
                Tag(p.x,Mathf.Max(8,Screen.height-p.y-48),180,range<=2.5f?"[E]   Help "+near.dog.name:$"Dog in trouble   {range:0} m");
            return;
        }
        if(phase==Phase.Running){Tag(Screen.width/2,26,270,active.dog.name+" is free!");return;}
        Tag(Screen.width/2,16,320,$"RESCUE   /   {active.dog.name}      {active.cut} / {active.loops.Length} cut");
        Tag(Screen.width/2,Screen.height-52,Mathf.Min(Screen.width-10,460),"Click each gold circle to cut the plastic    /    ESC   Leave");
        foreach(var loop in active.loops){
            if(!loop.gameObject.activeSelf || phase==Phase.Cutting && target==loop)continue;
            var p=Marker(loop);
            float radius=14+2*Mathf.Sin(Time.unscaledTime*5);
            GUI.DrawTexture(new Rect(p.x-radius,Screen.height-p.y-radius,2*radius,2*radius),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(255,205,62,255),3,radius);
        }
    }
}
