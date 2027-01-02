using UnityEngine;
using System.Linq;

[DefaultExecutionOrder(180)]
public sealed partial class ParkGarden : MonoBehaviour
{
    sealed class Plot {
        public Transform seed,tree,soil;
        public Vector3 size;
        public Vector3 Point=>seed.position;
        public float water,age;
        public bool Planted=>seed.gameObject.activeSelf || Grown;
        public bool Grown=>water>=1;
    }
    RebuildTruck truck;
    WindowRepair windows;
    Transform can,rose;
    Vector3 origin;
    Quaternion home;
    Plot[] plots;
    Transform[] drops;
    Material dirt,blue;
    bool equipped,watering;
    float ending=-1,initialFog;
    public int Grown=>plots.Count(p=>p.Grown);
    public bool Complete=>ending>=0;
    bool Active=>windows && windows.Restored && !Complete;
    Vector3 Position=>truck.Driving?truck.transform.position:truck.driver.transform.position;
    float Range(Vector3 point){var d=point-Position;d.y=0;return d.magnitude;}
    Plot Nearest(){
        Plot best=null;
        foreach(var p in plots)
            if(!p.Grown && (best==null || Range(p.Point)<Range(best.Point)))best=p;
        return best;
    }
    public Vector3 MapTarget => equipped ? Nearest().Point : origin;
    public bool Busy=>Active && !truck.Driving && (equipped || Range(origin)<2.2f);
    Transform Shape(PrimitiveType shape,Material mat,Vector3 scale){
        var obj=GameObject.CreatePrimitive(shape);
        obj.GetComponent<Collider>().enabled=false;
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        obj.transform.localScale=scale;
        obj.transform.SetParent(can.parent,true);
        return obj.transform;
    }
    // Keep the dry-season colours local to this level, including instanced grass blades.
    readonly System.Collections.Generic.List<(Renderer mesh, Color dry, Color green)> vegetation=new();
    MaterialPropertyBlock tint;
    float lastGrowth=-1;
    void PrepareVegetation(Transform[] park){
        foreach(var root in park){
            bool tree=root.name=="Tree";
            if(!tree && root.name!="Grass" && root.name!="Lawn")continue;
            foreach(var mesh in root.GetComponentsInChildren<Renderer>()){
                if(tree && !mesh.name.Contains("_Foliage"))continue;
                var material=mesh.sharedMaterial;
                if(!material || !material.HasProperty("_BaseColor"))continue;
                var green=material.GetColor("_BaseColor");
                var dry=tree ? Color.Lerp(green,new Color(.23f,.29f,.16f),.72f)
                    : root.name=="Lawn" ? new Color(.46f,.32f,.19f)
                    : Color.Lerp(new Color(.51f,.34f,.15f),new Color(.78f,.61f,.31f),green.g);
                vegetation.Add((mesh,dry,green));
            }
        }
        RefreshVegetation(0);
    }
    void RefreshVegetation(float growth){
        if(growth==lastGrowth)return;
        lastGrowth=growth;
        foreach(var plant in vegetation){
            if(growth>=1){plant.mesh.SetPropertyBlock(null);continue;}
            tint.SetColor("_BaseColor",Color.Lerp(plant.dry,plant.green,growth));
            plant.mesh.SetPropertyBlock(tint);
        }
    }

    public void Setup(RebuildTruck vehicle,WindowRepair previous){
        truck=vehicle;windows=previous;
        initialFog=RenderSettings.fogDensity;
        var park=GameObject.Find("03   Community park").transform.Cast<Transform>().ToArray();
        can=GameObject.Find("WateringCan").transform;
        origin=can.position;home=can.rotation;
        rose=can.GetComponentsInChildren<Transform>().First(t=>t.name.Contains("_Rose"));
        pose=truck.driver.GetComponent<PlayerAnimationController>();
        var parts=can.GetComponentsInChildren<Transform>();
        tank=parts.First(t=>t.name.Contains("_Tank"));
        handle=parts.Where(t=>t.name.Contains("_Handle")).OrderByDescending(t=>(t.position-tank.position).sqrMagnitude).First();
        var nozzle=can.InverseTransformDirection(rose.position-tank.position);
        nozzle.y=0;
        nozzleFrame=Quaternion.Inverse(Quaternion.LookRotation(nozzle));
        dirt=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.39f,.21f,.11f)};
        blue=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.15f,.83f,1)};
        var tree=park.First(t=>t.name=="Tree");
        plots=park.Where(t=>t.name=="Sapling").Select(seed=>{
            seed.gameObject.SetActive(false);
            var grown=Instantiate(tree,seed.position,tree.rotation,tree.parent);
            grown.gameObject.SetActive(false);
            var soil=Shape(PrimitiveType.Cylinder,dirt,new Vector3(1.32f,.04f,1.32f));
            soil.position=seed.position;
            soil.name="Planting bed";
            return new Plot{seed=seed,tree=grown,size=grown.localScale*.67f,soil=soil};
        }).ToArray();
        tint=new MaterialPropertyBlock();
        PrepareVegetation(park);
        drops=new Transform[18];
        for(int i=0;i<drops.Length;i++){
            drops[i]=Shape(PrimitiveType.Sphere,blue,new Vector3(.05f,.085f,.05f));
            drops[i].gameObject.SetActive(false);
        }
    }
    public bool Use(){
        if(!Busy)return false;
        if(!equipped){equipped=true;CampaignSave.Changed();MissionAudio.Play(MissionAudio.Cue.Pickup,.32f);return true;}
        var p=Nearest();
        if(p!=null && Range(p.Point)<=2.1f && !p.Planted){
            p.seed.gameObject.SetActive(true);CampaignSave.Changed();
            MissionAudio.Play(MissionAudio.Cue.Dig,.48f);
        }
        return true;
    }
    PlayerAnimationController pose;
    Transform handle,tank;
    Quaternion nozzleFrame;
    float pourBlend,pickup;
    Plot pouring;
    // The nozzle and both grips must follow this frame's final walking and turning pose.
    void LateUpdate(){
        if(!equipped || !Active || Time.timeScale<=0)return;
        var player=truck.driver.transform;
        float dt=Time.deltaTime;
        pickup=Mathf.MoveTowards(pickup,1,dt/.82f);
        float lift=Mathf.SmoothStep(0,1,pickup);
        float bend=Mathf.Sin(pickup*Mathf.PI);
        var target=pouring;
        if(target!=null){
            Vector3 aim=target.Point-Position;
            aim.y=0;
            if(aim.sqrMagnitude>.001f)
                player.rotation=Quaternion.RotateTowards(player.rotation,Quaternion.LookRotation(aim),dt*420f);
        }
        pourBlend=Mathf.MoveTowards(pourBlend,target!=null?1:0,dt*2.65f);
        float tilt=Mathf.SmoothStep(0,1,pourBlend);
        var facing=player.rotation;
        var grip=player.TransformPoint(new Vector3(.245f,1.30f+.13f*tilt-.46f*bend,.305f+.16f*tilt+.15f*bend));
        can.rotation=Quaternion.Slerp(home,facing*Quaternion.Euler(49*tilt,-21+12*tilt,0)*nozzleFrame,lift);
        can.position=Vector3.Lerp(origin,grip-(handle.position-can.position),lift);
        var wrist=handle.position-player.forward*.075f+player.right*.025f;
        var support=tank.position-player.right*.17f-player.forward*.08f-Vector3.up*.075f;
        if(pose)pose.PoseHands(wrist,support,lift,bend*.74f,5*lift+26*bend+17*tilt);
        for(int i=0;i<drops.Length;i++){
            var drop=drops[i];
            if(drop.gameObject.activeSelf!=watering)drop.gameObject.SetActive(watering);
            if(!watering)continue;
            float t=Mathf.Repeat(Time.time*2.1f+i/18f,1);
            var end=target.Point+new Vector3(Mathf.Sin(i*7),.075f,Mathf.Cos(i*7))*.32f;
            drop.position=Vector3.Lerp(rose.position,end,t)+Vector3.up*(.65f*t*(1-t));
        }
    }
    public void Water(bool held,float dt){
        if(!Active || !equipped)return;
        var p=Nearest();
        pouring=held && Time.timeScale>0 && pickup>=1 && p!=null && p.Planted && Range(p.Point)<=2.1f?p:null;
        watering=pouring!=null && pourBlend>=.72f;
        MissionAudio.Pour(watering);

        if(!watering)return;
        p.water=Mathf.Min(1,p.water+dt/1.8f);
        if(!p.Grown)return;
        foreach(var d in drops)d.gameObject.SetActive(false);
        watering=false;
        pouring=null;
        MissionAudio.Pour(false);
        MissionAudio.Play(MissionAudio.Cue.Leaves,.19f);
        p.seed.gameObject.SetActive(false);CampaignSave.Changed();
        p.tree.localScale=p.size*.18f;
        p.tree.gameObject.SetActive(true);
    }
    void Update(){
        if(!windows || !windows.Restored)return;
        if(Complete)return;
        Water(Input.GetMouseButton(0),Time.deltaTime);
        int mature=0;
        float growth=0;
        foreach(var p in plots){
            if(!p.Grown)continue;
            p.age=Mathf.Min(1,p.age+Time.deltaTime/2);
            p.tree.localScale=p.size*Mathf.SmoothStep(.18f,1,p.age);
            growth+=p.age;
            if(p.age>=1)mature++;
        }
        RefreshVegetation(growth/plots.Length);
        MissionAudio.Garden(growth/plots.Length);
        RenderSettings.fogDensity=Mathf.Lerp(initialFog,initialFog*.32f,growth/plots.Length);
        if(mature!=plots.Length)return;
        equipped=false;
        can.SetPositionAndRotation(origin,home);
        ending=Time.unscaledTime;
        MissionAudio.Play(MissionAudio.Cue.Success,.29f);
        gameObject.AddComponent<CityFinale>().Begin(truck,Grown);
    }
    void OnDisable()=>MissionAudio.Pour(false);
    void OnDestroy(){if(dirt)Destroy(dirt);if(blue)Destroy(blue);}
    static readonly Color Navy=new Color(.025f,.085f,.14f,.96f),Mint=new Color(.34f,.94f,.73f);
    static void Box(float x,float y,float w,float h,Color c,string text=""){
        var rect=new Rect(x,y,w,h);
        var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        if(text.Length>0)GUI.Label(rect,text,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
            fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=Color.white}});
    }
    void OnGUI(){
        if(!Active)return;
        var p=Nearest();
        RebuildHud.Card(5,Grown,5,$"Planted {plots.Count(q=>q.Planted)}/5    Grown {Grown}/5");
        if(p==null)return;
        Vector3 point=equipped?p.Point:origin;
        string action=!equipped?"Collect watering can":p.Planted?"Water sapling":"Plant sapling";
        var d=point-Position;
        string way=(d.z>1?"N":d.z< -1?"S":"")+(d.x>1?"E":d.x< -1?"W":"");
        bool near=Range(point)<=(equipped?2.1f:2.19f);
        string prompt=!near?$"{action}    {way}    {Range(point):0} m":truck.Driving?"Exit the truck":equipped && p.Planted?"Hold LEFT CLICK to water":"[E]  "+action;
        Box(Screen.width/2-185,Screen.height-106,370,38,Navy,prompt);
        if(equipped && p.Planted){
            Box(Screen.width/2-185,Screen.height-68,370,6,Color.gray);
            Box(Screen.width/2-185,Screen.height-68,370*p.water,6,Mint);
        }
        var pt=truck.follow.GetComponent<Camera>().WorldToScreenPoint(point+Vector3.up*1.9f);
        if(pt.z>0 && pt.y>140 && pt.y<Screen.height-25 && pt.x>100 && pt.x<Screen.width-100)
            Box(pt.x-98,Screen.height-pt.y-16,196,32,Navy,action);
    }
}






