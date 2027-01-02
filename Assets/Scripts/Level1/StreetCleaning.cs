using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(190)]
public sealed partial class StreetCleaning : MonoBehaviour
{
    const int W=192,H=128;
    public Transform station,gun;
    public MeshRenderer[] areas;
    public Material sprayMaterial;
    public AudioClip water;
    static readonly string[] Names={"Bus stop","Shop street","Park gate"};
    static Color32 Wet(int i){
        float glint=Mathf.PerlinNoise((i%W)*.09f,(i/W)*.38f);
        return new Color32(24,51,72,(byte)(36+glint*48));
    }
    public int Washed {get;private set;}
    public bool Complete=>Washed==areas.Length;
    class Surface {
        public Texture2D map;
        public Color32[] pixels;
        public int total,left;
        public readonly bool[] washed=new bool[W*H];
        public float Progress=>1f-(float)left/total;
    }
    Surface[] surfaces;
    CharacterController player;
    PlayerAnimationController pose;
    WasteScoreManager score;
    EcoHUD hud;
    Camera cam;
    CameraFollow follow;
    AudioSource spray;
    LineRenderer stream;
    ParticleSystem mist;
    readonly List<Renderer> hidden=new();
    Vector3 gunHome,eye;
    Quaternion orientation,gunAngle;
    float fov,range,finish;
    bool equipped,following;
    int nearest,active=-1;
    Vector2 pointer;
    Vector3 Destination=>equipped?areas[nearest].transform.position:station.position;

    public static Texture2D Stain(int kind){
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[W*H];
        var rng=new System.Random(201+kind);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float u=2f*x/W-1,v=2f*y/H-1;
            float noise=Mathf.PerlinNoise(5*u+9*kind+21,5*v+9);
            float grit=Mathf.PerlinNoise(22*u+8,22*v+26);
            float edge=u*u+v*v+.65f*(noise-.5f)+.16f*(grit-.5f);
            if(edge>.72f || Mathf.Abs(u)>.976f || Mathf.Abs(v)>.976f)continue;
            float a=1-Mathf.SmoothStep(0,1,(edge-.51f)/.21f);
            float f=.44f+.44f*noise+.25f*grit+.12f*(float)rng.NextDouble();
            Color color=kind switch {
                0=>new Color(.61f,.34f,.135f)*f,
                1=>Color.Lerp(new Color(.083f,.065f,.12f),new Color(.25f,.39f,.42f),Mathf.Pow(.5f+.5f*Mathf.Sin(noise*24+edge*15),4)*.7f)*f,
                _=>Color.Lerp(new Color(.26f,.19f,.105f),new Color(.69f,.56f,.15f),grit*noise)*f
            };
            if(kind==2 && grit>.73f)color=new Color(.71f,.77f,.72f);
            color.a=a>.13f?a:0;
            pixels[y*W+x]=color;
        }
        tex.SetPixels32(pixels);tex.Apply();return tex;
    }

    public void Setup(WasteScoreManager manager,EcoHUD overlay){
        score=manager;hud=overlay;
        player=FindFirstObjectByType<CharacterController>();
        pose=player.GetComponent<PlayerAnimationController>();
        cam=Camera.main;follow=cam.GetComponent<CameraFollow>();
        gunHome=gun.position;gunAngle=gun.rotation;
        surfaces=new Surface[areas.Length];
        for(int i=0;i<areas.Length;i++){
            var s=surfaces[i]=new Surface();
            s.map=Instantiate((Texture2D)areas[i].sharedMaterial.mainTexture);
            s.pixels=s.map.GetPixels32();
            foreach(var p in s.pixels)if(p.a>0)s.total++;
            s.left=s.total;
            var props=new MaterialPropertyBlock();
            props.SetTexture("_MainTex",s.map);areas[i].SetPropertyBlock(props);
        }
        spray=gameObject.AddComponent<AudioSource>();
        spray.clip=water;spray.loop=true;spray.volume=.35f;spray.pitch=1.42f;
        stream=gameObject.AddComponent<LineRenderer>();
        stream.enabled=false;stream.sharedMaterial=sprayMaterial;
        stream.startWidth=.016f;stream.endWidth=.075f;stream.positionCount=2;
        mist=new GameObject("Splash").AddComponent<ParticleSystem>();
        mist.transform.SetParent(transform,false);
        mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=mist.main;main.useUnscaledTime=true;main.startLifetime=.23f;
        main.startSize=new ParticleSystem.MinMaxCurve(.009f,.043f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.6f,2.2f);
        main.gravityModifier=1;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=mist.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.135f;shape.angle=69;
        mist.transform.rotation=Quaternion.Euler(-90,0,0);
        var emission=mist.emission;emission.rateOverTime=260;
        mist.GetComponent<ParticleSystemRenderer>().sharedMaterial=sprayMaterial;
    }
    void Update(){
        if(active>=0){
            if(finish>0){
                finish-=Time.unscaledDeltaTime;
                if(finish<=0)Leave();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)){Leave();return;}
            Aim(Input.mousePosition,Input.GetMouseButton(0));
            return;
        }
        if(Time.timeScale<=0 || Complete)return;
        if(equipped){
            float best=float.MaxValue;
            for(int i=0;i<areas.Length;i++){
                float distance=Vector3.Distance(areas[i].transform.position,player.transform.position);
                if(surfaces[i].left>0 && distance<best){nearest=i;best=distance;}
            }
        }
        var v=Destination-player.transform.position;
        range=v.magnitude;
        string dir=(Mathf.Abs(v.z)>1?(v.z>0?"N":"S"):"")+(Mathf.Abs(v.x)>1?(v.x>0?"E":"W"):"");
        string name=equipped?Names[nearest]:"Washer";
        hud.WashStatus(Washed,range<=2.55f?(equipped?"[E]   Wash "+name:"[E]   Take washer"):$"{name}    {dir}    {range:0} m",false);
        if(Input.GetKeyDown(KeyCode.E))Use();
    }
    void LateUpdate(){
        if(!equipped || active>=0 || Complete)return;
        gun.gameObject.SetActive(Time.timeScale>0);
        if(Time.timeScale<=0)return;
        var p=player.transform;
        var grip=p.TransformPoint(.19f,1.19f,.33f);
        var rot=p.rotation*Quaternion.Euler(21,-42,0);
        gun.SetPositionAndRotation(grip,rot*Quaternion.Euler(0,180,0));
        if(pose)pose.PoseHands(grip-Vector3.up*.115f,grip+rot*new Vector3(0,-.04f,.32f),1,0,4);
    }
    void Use(){
        if(range>2.55f || Time.timeScale<=0 || Complete)return;
        if(!equipped){equipped=true;CampaignSave.Changed();CityAudio.Live?.Play("Level3/Pickup",.3f);return;}
        active=nearest;finish=0;
        eye=cam.transform.position;orientation=cam.transform.rotation;fov=cam.fieldOfView;
        following=follow.enabled;follow.enabled=false;
        foreach(var r in player.GetComponentsInChildren<Renderer>()){
            if(r.forceRenderingOff)continue;
            hidden.Add(r);r.forceRenderingOff=true;
        }
        Time.timeScale=0;hud.WashStatus(Washed,"",true);
        cam.fieldOfView=58;
        var point=areas[active].transform.position;
        cam.transform.position=point+new Vector3(0,1.94f,-2.05f)*Mathf.Max(1,1.78f/cam.aspect);
        cam.transform.LookAt(point-Vector3.forward*.26f);
        gun.gameObject.SetActive(true);
        Aim(Input.mousePosition,false);
    }
    void Aim(Vector2 mouse,bool pressed){
        var root=areas[active].transform.position;
        if(!cam.pixelRect.Contains(mouse)){
            mouse=new Vector2(Screen.width*.5f,Screen.height*.5f);
            pressed=false;
        }
        pointer=mouse;
        var ray=cam.ScreenPointToRay(pointer);
        if(!new Plane(Vector3.up,root).Raycast(ray,out var depth)){StopJet();return;}
        var hit=ray.GetPoint(depth);
        var grip=cam.transform.TransformPoint(.285f,-.213f,.49f);
        var rot=Quaternion.LookRotation(hit-grip);
        gun.SetPositionAndRotation(grip,rot*Quaternion.Euler(0,180,0));
        if(!pressed || depth>7){StopJet();return;}
        stream.enabled=true;stream.SetPosition(0,grip+rot*Vector3.forward*.76f);stream.SetPosition(1,hit);
        mist.transform.position=hit;
        if(!mist.isPlaying)mist.Play();
        if(!spray.isPlaying){CityAudio.Live?.Play("Level3/Switch",.27f);spray.Play();}
        Wash(hit-root);
    }
    void Wash(Vector3 point){
        var s=surfaces[active];
        int x=Mathf.RoundToInt(W*(.5f+point.x/3.6f)),y=Mathf.RoundToInt(H*(.5f+point.z/2.4f));
        const int radius=13;
        bool changed=false;
        for(int j=Mathf.Max(0,y-radius);j<=Mathf.Min(H-1,y+radius);j++)
        for(int i=Mathf.Max(0,x-radius);i<=Mathf.Min(W-1,x+radius);i++){
            int n=j*W+i;
            if(s.pixels[n].a==0 || s.washed[n] || (i-x)*(i-x)+(j-y)*(j-y)>radius*radius)continue;
            s.washed[n]=true;s.pixels[n]=Wet(n);s.left--;changed=true;
        }
        if(!changed)return;
        if(s.Progress>=.95f){
            for(int i=0;i<s.pixels.Length;i++)if(s.pixels[i].a>0)s.pixels[i]=Wet(i);
            s.left=0;Washed++;if(Washed==3)Achievements.Award(Badge.StreetHero);CampaignSave.Changed();CityAudio.Live?.Success();finish=1.15f;StopJet();
        }
        s.map.SetPixels32(s.pixels);s.map.Apply(false);
    }
    void StopJet(){
        stream.enabled=false;
        if(mist.isPlaying)mist.Stop();
        if(spray.isPlaying){spray.Stop();CityAudio.Live?.Play("Level3/Latch",.2f);}
    }
    void Leave(){
        CampaignSave.Changed();
        StopJet();mist.Clear();
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        hidden.Clear();cam.transform.SetPositionAndRotation(eye,orientation);cam.fieldOfView=fov;
        follow.enabled=following;Time.timeScale=1;active=-1;
        if(Washed>0 && surfaces[nearest].left==0)areas[nearest].enabled=false;
        if(Complete)gun.SetPositionAndRotation(gunHome,gunAngle);
        hud.WashStatus(Washed,Complete?"Streets clean":"",false);
        score.CheckCompletion();
    }
    void OnDestroy(){
        if(active>=0)Time.timeScale=1;
        if(surfaces!=null)foreach(var s in surfaces)if(s!=null && s.map)Destroy(s.map);
    }

    static readonly Color Mint=new Color32(87,239,186,255);
    static void Box(Rect r,Color c,float radius)=>GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    static void Tag(float x,float y,float w,string text){
        var r=new Rect(x-w/2,y,w,36);
        Box(r,new Color32(6,27,43,245),10);
        GUI.Label(r,text,new GUIStyle(GUI.skin.label){normal={textColor=Mint},fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter});
    }
    void OnGUI(){
        if(active<0){
            if(Complete || Time.timeScale<=0 || range>13)return;
            var p=cam.WorldToScreenPoint(Destination+Vector3.up*(equipped?1.25f:2.65f));
            if(p.z>0 && p.x>110 && p.x<Screen.width-110 && p.y>60 && p.y<Screen.height-34)
                Tag(p.x,Screen.height-p.y-40,214,(range<=2.55f?"[E]   ":"")+(equipped?"Wash "+Names[nearest]:"Take pressure washer"));
            return;
        }
        float mid=Screen.width*.5f,progress=surfaces[active].Progress;
        Tag(mid,16,316,$"{Names[active].ToUpperInvariant()}     /     {progress*100:0}% clean");
        Box(new Rect(mid-140,49,280,6),Color.black,3);
        if(progress>0)Box(new Rect(mid-140,49,280*progress,6),Mint,3);
        Tag(mid,Screen.height-51,Mathf.Min(446,Screen.width-12),finish>0?"Street clean!":"Hold left click to spray     /     ESC   Leave");
        if(finish<=0)GUI.DrawTexture(new Rect(pointer.x-10,Screen.height-pointer.y-10,20,20),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Color.white,2,10);
    }
}
