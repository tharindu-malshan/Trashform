using UnityEngine;
using System.Collections.Generic;

public sealed partial class DrainCleaning : MonoBehaviour
{
    public const int Count=3;
    [System.Serializable]
    public sealed class Site {
        public Transform root,water,bin;
        public Transform[] foam=new Transform[24];
        public List<Transform> litter=new();
        public int number,total;
        public bool cleared;
        public Vector3 Point=>root.position;
    }
    public Site[] sites=new Site[Count];
    readonly List<Renderer> hidden=new();
    WasteScoreManager score;
    EcoHUD hud;
    CharacterController player;
    Camera cam;
    CameraFollow follow;
    Site current,nearest;
    Transform held;
    Vector3 home,eye;
    Quaternion angle;
    float fov,elapsed,range;
    bool following;
    public int Cleared {get;private set;}
    static readonly Color Mint=new Color32(87,239,186,255);

    public void Setup(WasteScoreManager manager,EcoHUD overlay){
        score=manager;hud=overlay;
        player=FindFirstObjectByType<CharacterController>();
        cam=Camera.main;
        follow=cam.GetComponent<CameraFollow>();
        foreach(var site in sites){
            original.Add(site.litter.ToArray());
            site.bin.gameObject.SetActive(false);
            foreach(var bead in site.foam)bead.gameObject.SetActive(false);
        }
    }

    void Update(){
        if(current!=null){
            CityAudio.Live?.Drain(current.litter.Count==0 ? 9 : 1);
            if(current.litter.Count==0){
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0,1,elapsed/1.65f);
                current.water.localScale=new Vector3(1-t,1,1-t);
                current.water.localRotation=Quaternion.Euler(0,t*125,0);
                for(int i=0;i<current.foam.Length;i++){
                    var bead=current.foam[i];
                    float u=Mathf.Repeat(elapsed*1.55f+i*.38197f,1);
                    float a=i*2.4f+u*.8f;
                    float radius=(1-u)*(1-t);
                    var start=new Vector3(1.22f*Mathf.Cos(a),0,.9f*Mathf.Sin(a));
                    var gap=new Vector3((i%12-5.5f)*.112f,0,.23f*Mathf.Sin(i));
                    bead.localPosition=Vector3.Lerp(gap,start,radius)+Vector3.up*(.05f+.09f*Mathf.Sin(u*Mathf.PI));
                    bead.gameObject.SetActive(t<.94f);
                }
                if(t>=1){
                    current.water.gameObject.SetActive(false);
                    current.cleared=true;Cleared++;if(Cleared==3)Achievements.Award(Badge.DrainMaster);CampaignSave.Changed();CityAudio.Live?.Success();
                    Leave();
                    score.CheckCompletion();
                }
            }else if(Input.GetKeyDown(KeyCode.Escape))Leave();
            else Drag(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            return;
        }
        if(Time.timeScale<=0 || Cleared==Count)return;
        nearest=null;range=float.MaxValue;
        foreach(var site in sites){
            if(site.cleared)continue;
            float d=Vector3.Distance(player.transform.position,site.Point);
            if(d<range){range=d;nearest=site;}
        }
        CityAudio.Live?.Drain(range);
        var offset=nearest.Point-player.transform.position;
        string way=(Mathf.Abs(offset.z)>1?(offset.z>0?"N":"S"):"")+(Mathf.Abs(offset.x)>1?(offset.x>0?"E":"W"):"");
        hud.DrainStatus(Cleared,range<=2.5f?"[E]   Clear drain "+nearest.number:$"Drain {nearest.number}     {way}   {range:0} m",false);
        if(Input.GetKeyDown(KeyCode.E))Enter();
    }

    void Enter(){
        if(nearest==null || nearest.cleared || range>2.5f || Time.timeScale<=0)return;
        current=nearest;elapsed=0;
        eye=cam.transform.position;angle=cam.transform.rotation;fov=cam.fieldOfView;
        following=follow.enabled;follow.enabled=false;
        foreach(var r in player.GetComponentsInChildren<Renderer>()){
            if(r.forceRenderingOff)continue;
            hidden.Add(r);r.forceRenderingOff=true;
        }
        current.bin.gameObject.SetActive(true);
        hud.DrainStatus(Cleared,"",true);
        Time.timeScale=0;
        var focus=current.Point+new Vector3(.4f,.1f,0);
        cam.fieldOfView=49;
        cam.transform.position=focus+new Vector3(0,2.27f,-.93f)*Mathf.Max(1,1.47f/cam.aspect);
        cam.transform.LookAt(focus);
    }
    void Leave(){
        if(held)held.localPosition=home;
        held=null;
        current.bin.gameObject.SetActive(false);
        current=nearest=null;
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        hidden.Clear();
        cam.transform.SetPositionAndRotation(eye,angle);cam.fieldOfView=fov;
        follow.enabled=following;Time.timeScale=1;
        hud.DrainStatus(Cleared,Cleared==Count?"All drains flowing":"",false);
    }

    Vector2 ScreenPoint(Transform obj)=>cam.WorldToScreenPoint(obj.position);
    void Drag(Vector2 mouse,bool down,bool up){
        if(down && !held){
            float closest=Mathf.Max(25,Screen.height*.08f);
            foreach(var piece in current.litter){
                float d=Vector2.Distance(ScreenPoint(piece),mouse);
                if(d>=closest)continue;
                closest=d;held=piece;home=piece.localPosition;
            }
        }
        if(!held)return;
        if(down)CityAudio.Live?.Play("Level3/Pickup",.24f);
        var ray=cam.ScreenPointToRay(mouse);
        var plane=new Plane(Vector3.up,current.Point+Vector3.up*.34f);
        if(plane.Raycast(ray,out float distance))held.position=ray.GetPoint(distance);
        if(!up)return;
        var bin=current.bin;
        var drop=new Plane(Vector3.up,bin.position+Vector3.up*.1f);
        if(drop.Raycast(ray,out distance)){
            var delta=ray.GetPoint(distance)-bin.position;
            if(Mathf.Abs(delta.x)<.4f && Mathf.Abs(delta.z)<.5f){
                current.litter.Remove(held);CampaignSave.Changed();
                CityAudio.Live?.Play("Level3/Knock",.3f);
                if(current.litter.Count==0)CityAudio.Live?.Play("Level1/Drain",.4f);
                held.SetParent(bin,false);
                int i=current.litter.Count;
                held.localPosition=new Vector3((i%2-.5f)*.24f,.1f+i*.017f,(i%3-1)*.23f);
                held=null;
                return;
            }
        }
        held.localPosition=home;held=null;
    }

    static void Tag(float x,float y,float width,string text,Color color){
        var rect=new Rect(x-width/2,y,width,36);
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(6,27,43,246),0,9);
        GUI.Label(rect,text,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=15,normal={textColor=color}});
    }
    void OnGUI(){
        if(current!=null){
            int left=current.litter.Count;
            Tag(Screen.width/2,15,320,$"DRAIN  0{current.number}    /    {current.total-left} of {current.total} removed",Mint);
            if(left>0){
                var p=ScreenPoint(current.bin);
                Tag(p.x,Screen.height-p.y-Screen.height*.24f,102,"BIN",Mint);
            }
            Tag(Screen.width/2,Screen.height-54,Mathf.Min(420,Screen.width-8),left==0?"Water flowing again!":"Drag litter into the green bin    /    ESC   Leave",Color.white);
        }else if(Time.timeScale>0 && nearest!=null && range<12){
            var p=cam.WorldToScreenPoint(nearest.Point+Vector3.up*1.65f);
            if(p.z>0 && p.x>90 && p.x<Screen.width-90 && p.y>75 && p.y<Screen.height-55)
                Tag(p.x,Screen.height-p.y-18,175,range<=2.5f?"[E]  Clear drain":$"Blocked drain   {range:0} m",Mint);
        }
    }
    void OnDestroy(){
        if(current!=null)Time.timeScale=1;
    }
}
