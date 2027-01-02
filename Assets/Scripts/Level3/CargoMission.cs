using UnityEngine;
using System.Linq;

[RequireComponent(typeof(RebuildTruck))]
public sealed partial class CargoMission : MonoBehaviour
{
    // Ordered by WasteType. Keep the manifest across the scene load and editor reload-free sessions separate.
    static int[] manifest;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetProgress() => manifest = null;
    public static void Dispatch(int[] counts) => manifest = (int[])counts.Clone();

    public GameObject[] products;
    public GameObject pallet;
    public Transform depot, destination;
    public int Loaded { get; private set; }
    public int Deliveries { get; private set; }
    public bool Delivered => Deliveries == 4;
    public bool DeliveredTo(WasteType type) => delivered[(int)type];
    public bool CanDrive => Loaded == 4;
    public int Quantity(WasteType type) => amounts[(int)type];

    RebuildTruck truck;
    CargoLift lift;
    ParkRestoration park;
    BoxDelivery boxes;
    StationRepair station;
    WindowRepair windows;
    ParkGarden garden;
    public bool Busy => (lift && lift.Busy) || (garden && garden.Busy) || (windows && windows.Busy) || (station && station.Busy) || (park && park.Carrying) || (boxes && (boxes.Busy));
    int[] amounts;
    readonly Transform[] packs = new Transform[4];
    readonly bool[] onboard = new bool[4];
    readonly string[] names = {"Plastic blocks","Recycled paper","Metal bars","Glass panels"};
    readonly string[] colors = {"64BCFF","FFD363","FF747D","57EFBA"};
    int carrying = -1;
    int total, units;
    readonly bool[] delivered = new bool[4];
    readonly GameObject[] zones = new GameObject[4];
    readonly Transform[] sites = new Transform[4];
    readonly Color[] tint = new Color[4];
    readonly string[] places = {"Public Park","Packing Centre","Bus Station","North Apartments"};
    readonly Vector3[] bays = {
        new Vector3(-32,.14f,16), new Vector3(-16,.14f,-32),
        new Vector3(-16,.14f,0), new Vector3(16,.14f,32)
    };
    int received;
    public int DeliveredUnits=>received;
    public void ClearWorksites(){
        foreach(var site in sites){
            foreach(Transform child in site){
                child.gameObject.SetActive(false);
            }
        }
    }
    int ClosestStop(){
        int choice=-1;
        float best=float.MaxValue;
        for(int i=0;i<4;i++){
            float d=Distance(transform.position,bays[i]);
            if(!delivered[i] && d<best){choice=i;best=d;}
        }
        return choice;
    }
    Vector3 Rear => transform.TransformPoint(0,0,-3.45f);
    Vector3 Player => truck.driver.transform.position;
    static float Distance(Vector3 a,Vector3 b) { a.y=b.y=0; return Vector3.Distance(a,b); }
    bool Parked {
        get {
            int i=ClosestStop();
            if(i<0)return false;
            var d=transform.position-bays[i];
            return i==0 ? Mathf.Abs(d.x)<=2.6f && Mathf.Abs(d.z)<=4.5f :
                Mathf.Abs(d.z)<=2.6f && Mathf.Abs(d.x)<=4.5f;
        }
    }
    public bool Unloading => CanDrive && !Delivered && Parked && AtRear;
    bool AtRear => Distance(Player,Rear)<2.6f;
    public bool NearTailgate => truck && !truck.Driving && Distance(Player,Rear)<4.2f;
    public bool Transferring => lift && lift.Transferring;
    Vector3 Origin(int i) => depot.position + Vector3.back * (2*i);
    Vector3 Site(int i) => (i==2?Vector3.left*5:Vector3.zero)+bays[i]+(i==0?Vector3.right:Vector3.back)*5.3f+Vector3.up*.06f;

    static Transform Spawn(GameObject prefab, Vector3 at, float width)
    {
        var t=Instantiate(prefab).transform;
        var meshes=t.GetComponentsInChildren<Renderer>();
        var bounds=meshes[0].bounds;
        foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        float scale=width/bounds.size.x;
        var root=new GameObject(prefab.name+" batch").transform;
        t.localScale*=scale;
        t.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
        t.SetParent(root,true);
        root.position=at;
        return root;
    }

    void Start()
    {
        truck=GetComponent<RebuildTruck>();
        gameObject.AddComponent<MissionAudio>();
        lift=truck.driver.gameObject.AddComponent<CargoLift>();
        park=gameObject.AddComponent<ParkRestoration>();
        park.Prepare(truck);
        amounts=manifest;
#if UNITY_EDITOR
        if(amounts==null) amounts=new[]{5,10,5,5};
#endif
        if(amounts==null){Debug.LogError("Start from Level 2 to deliver materials.");return;}
        total=amounts.Sum();
        for(int i=0;i<4;i++){
            var platform=Spawn(pallet,Origin(i),1.2f);
            platform.SetParent(depot,true);
            BuildStop(i);
            packs[i]=Spawn(products[i],Origin(i)+Vector3.up*.18f,.94f);
            if(i==(int)WasteType.Paper){
                boxes=gameObject.AddComponent<BoxDelivery>();
                boxes.Setup(this,park,sites[i],packs[i]);
            }
        }
        station=gameObject.AddComponent<StationRepair>();
        station.Setup(truck,boxes,packs[(int)WasteType.Metal],Quantity(WasteType.Metal));
        windows=gameObject.AddComponent<WindowRepair>();
        windows.Setup(truck,station,packs[(int)WasteType.Glass],Quantity(WasteType.Glass));
        garden=gameObject.AddComponent<ParkGarden>();
        garden.Setup(truck,windows);
        var saved=CampaignSave.Take(3);
#if UNITY_EDITOR
        if(CampaignSave.PreviewingEnding)saved=EndingStart();
#endif
        if(saved!=null)StartCoroutine(ResumeAfterStart(saved));
    }

    int Nearest()
    {
        int choice=-1;
        float range=1.85f;
        for(int i=0;i<4;i++){
            if(onboard[i])continue;
            float d=Distance(Player,Origin(i));
            if(d<range){choice=i;range=d;}
        }
        return choice;
    }

    // Handle cargo before the truck's proximity check so one E press has only one effect.
    public bool HandleUse()
    {
        if(lift && lift.Busy)return true;
        if(Delivered)return garden.Use() || windows.Use() || station.Use() || boxes.Use() || park.TryPickup();
        if(amounts==null)return true;
        if(CanDrive){
            if(!Unloading)return false;
            int stop=ClosestStop();
            var bundle=packs[stop];
            var site=sites[stop];
            lift.Place(bundle,site,site.InverseTransformPoint(Site(stop)+Vector3.up*.18f),Rear,true,()=>{
                delivered[stop]=true;
                received+=amounts[stop];
                Deliveries++;if(Deliveries==4)Achievements.Award(Badge.DeliveryHero);CampaignSave.Changed();
                truck.Sounds.UnloadCargo();
                if(Delivered)park.Begin(packs[(int)WasteType.Plastic]);
                zones[stop].SetActive(false);
            });
            return true;
        }
        if(carrying<0){
            carrying=Nearest();
            if(carrying>=0){
                truck.Sounds.Pickup();
                lift.Pick(packs[carrying]);CampaignSave.Changed();
            }
        }else if(AtRear){
            int i=carrying;
            var slot=new Vector3(i%2==0?-.53f:.53f,-.385f,-.25f-(i/2)*1.72f);
            lift.Place(packs[i],transform,slot,Rear,false,()=>{
                units+=amounts[i];onboard[i]=true;Loaded++;CampaignSave.Changed();carrying=-1;
                truck.Sounds.LoadCargo();
            });
        }
        return true;
    }


    Material paint;
    void BuildStop(int i){
        ColorUtility.TryParseHtmlString("#"+colors[i],out tint[i]);
        if(!paint)paint=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        var site=sites[i]=new GameObject(places[i]).transform;
        site.SetParent(destination,true);
        site.position=Site(i);
        site.rotation=Quaternion.Euler(0,i==0?-90:0,0);
        Spawn(pallet,Site(i),1.2f).SetParent(site,true);
        var zone=zones[i]=new GameObject("Parking bay");
        zone.transform.SetParent(site,false);
        zone.transform.position=bays[i];
        void Block(Transform parent,Vector3 at,Vector3 size,Color c){
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.GetComponent<Collider>().enabled=false;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent,false);
            part.transform.localPosition=at;part.transform.localScale=size;
            var renderer=part.GetComponent<Renderer>();
            renderer.sharedMaterial=paint;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",c);
            renderer.SetPropertyBlock(props);
        }
        foreach(int sign in new[]{-1,1}){
            Block(zone.transform,new Vector3(0,0,sign*2.6f),new Vector3(9,.015f,.13f),tint[i]);
            Block(zone.transform,new Vector3(sign*4.5f,0,0),new Vector3(.13f,.015f,5.3f),tint[i]);
            Block(site,new Vector3(sign*1.3f,1.1f,0),new Vector3(.1f,2.2f,.1f),Color.gray);
            Block(site,new Vector3(sign*2,0,0),new Vector3(1,.16f,.36f),tint[i]);
        }
        Block(site,new Vector3(0,2.23f,0),new Vector3(3.35f,.94f,.12f),new Color(.025f,.09f,.15f));
        Block(site,new Vector3(0,2.72f,0),new Vector3(3.35f,.07f,.13f),tint[i]);
        var signText=new GameObject("Site sign").AddComponent<TextMesh>();
        signText.transform.SetParent(site,false);
        signText.transform.localPosition=new Vector3(0,2.22f,i==1?-.085f:.085f);
        signText.transform.localRotation=Quaternion.Euler(0,i==1?0:180,0);
        signText.text=places[i].ToUpperInvariant()+"\n"+names[i];
        signText.anchor=TextAnchor.MiddleCenter;signText.alignment=TextAlignment.Center;
        signText.fontSize=64;signText.characterSize=.026f;signText.color=tint[i];
        if(i==3){
            // The north block gets its own repair scaffold and safety rails.
            for(int k=-1;k<=1;k++){
                Block(site,new Vector3(k*1.6f,2.6f,-.7f),new Vector3(.08f,5.2f,.08f),Color.gray);
                Block(site,new Vector3(0,3.7f+k*.6f,-.7f),new Vector3(3.3f,.07f,.08f),tint[i]);
            }
        }
    }
    void OnDestroy(){if(paint)Destroy(paint);}

    GUIStyle label,center;
    static void RectFill(Rect rect,Color color){
        Color before=GUI.color;GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=before;
    }
    static readonly Color Navy=new Color(.025f,.09f,.15f,.96f);
    void Map(int nearest){
        float x=Screen.width-196,y=18;
        RectFill(new Rect(x,y,178,178),Navy);
        x+=89;y+=89;
        Vector2 Project(Vector3 p)=>new Vector2(x+p.x*1.78f,y-p.z*1.78f);
        foreach(int street in new[]{-32,0,32}){
            Color road=new Color(.22f,.34f,.42f);
            RectFill(new Rect(x-84,y+street*1.78f-6,168,12),road);
            RectFill(new Rect(x+street*1.78f-6,y-84,12,168),road);
        }
        for(int i=0;i<4;i++){
            if(delivered[i])continue;
            var pt=Project(bays[i]);
            if(i==nearest)RectFill(new Rect(pt.x-11,pt.y-11,22,22),Color.white);
            RectFill(new Rect(pt.x-9,pt.y-9,18,18),tint[i]);
            GUI.Label(new Rect(pt.x-10,pt.y-11,20,22),"<color=#082037>"+(i+1)+"</color>",center);
        }
        var pos=Project(transform.position);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(transform.eulerAngles.y,pos);
        RectFill(new Rect(pos.x-4,pos.y-7,8,14),Color.white);
        RectFill(new Rect(pos.x-6,pos.y-8,12,4),Color.cyan);
        GUI.matrix=matrix;
        if(!truck.Driving){
            var foot=Project(Player);
            RectFill(new Rect(foot.x-3,foot.y-3,6,6),Color.yellow);
        }
        GUI.Label(new Rect(x-20,y-91,40,22),"N",center);
    }

    void MissionMap(){
        if(Time.timeScale<=0 || boxes.Open || station.Open || windows.Open || garden.Complete)return;
        Vector3 target;
        string title;
        if(park.Completed<5){target=park.MapTarget;title=park.Carrying?"Build site":"Plastic";}
        else if(boxes.Available && boxes.Finished<3){target=boxes.MapTarget;title=boxes.TargetName;}
        else if(boxes.Restored && !station.Complete){target=station.MapTarget;title="Station";}
        else if(station.Restored && !windows.Complete){target=windows.MapTarget;title="Apartments";}
        else if(windows.Restored && garden.Grown<5){target=garden.MapTarget;title="Garden";}
        else return;

        var from=truck.Driving?transform.position:Player;
        var mid=(from+target)*.5f;
        float distance=Distance(from,target);
        float size=Mathf.Min(184,Screen.width*.26f,Screen.height*.34f);
        float half=size*.5f;
        float zoom=(half-20)/Mathf.Max(10,Mathf.Abs(from.x-mid.x),Mathf.Abs(from.z-mid.z));
        Vector2 Point(Vector3 p)=>new Vector2(half+(p.x-mid.x)*zoom,half-(p.z-mid.z)*zoom);
        var origin=new Rect(Screen.width-size-16,16,size,size);
        RectFill(new Rect(origin.x-2,origin.y-2,size+4,size+33),Navy);
        GUI.BeginGroup(origin);
        RectFill(new Rect(0,0,size,size),new Color(.1f,.19f,.25f));
        void Block(float x,float z,float w,float h,Color color){
            var p=Point(new Vector3(x,0,z));
            RectFill(new Rect(p.x-w*zoom/2,p.y-h*zoom/2,w*zoom,h*zoom),color);
        }
        Block(-16,16,22,22,new Color(.08f,.35f,.29f));
        var path=new Color(.3f,.46f,.39f);
        Block(-16,16,2,22,path);Block(-16,16,22,2,path);
        var road=new Color(.23f,.33f,.4f);
        for(int i=-32;i<=32;i+=32){
            Block(i,0,8,100,road);Block(0,i,100,8,road);
        }
        var a=Point(from);var b=Point(target);
        var mint=new Color(.34f,.99f,.73f);
        float length=Vector2.Distance(a,b);
        for(float i=10;i<length-10;i+=8){
            var dot=Vector2.Lerp(a,b,i/length);
            RectFill(new Rect(dot.x-1.5f,dot.y-1.5f,3,3),mint);
        }
        var matrix=GUI.matrix;
        var car=Point(transform.position);
        GUIUtility.RotateAroundPivot(transform.eulerAngles.y,car);
        RectFill(new Rect(car.x-4,car.y-7,8,14),Color.white);
        RectFill(new Rect(car.x-6,car.y-8,12,4),Color.cyan);
        GUI.matrix=matrix;
        float radius=9+Mathf.Sin(Time.unscaledTime*4)*1.5f;
        GUIUtility.RotateAroundPivot(45,b);
        RectFill(new Rect(b.x-radius,b.y-radius,2*radius,2*radius),mint);
        RectFill(new Rect(b.x-5,b.y-5,10,10),Navy);
        GUI.matrix=matrix;
        if(!truck.Driving){
            RectFill(new Rect(a.x-6,a.y-6,12,12),Navy);
            RectFill(new Rect(a.x-4,a.y-4,8,8),Color.yellow);
        }
        GUI.Label(new Rect(half-15,0,30,20),"N",center);
        GUI.EndGroup();
        GUI.Label(new Rect(origin.x,origin.yMax,size,28),$"<color=#57EFBA>{title}</color>   {distance:0} m",center);
    }

    void OnGUI(){
        if(amounts==null)return;
        label ??= new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,richText=true,alignment=TextAnchor.MiddleLeft};
        center ??= new GUIStyle(label){alignment=TextAnchor.MiddleCenter};
        if(Delivered){MissionMap();return;}
        int stop=ClosestStop();
        if(Event.current.type==EventType.Repaint){
            var rows=new string[4];
            var status=new string[4];
            for(int i=0;i<4;i++){
                rows[i]=CanDrive?$"{i+1}  {places[i]}":names[i];
                status[i]=CanDrive?(delivered[i]?"Done":$"{Distance(transform.position,bays[i]):0} m"):$"{(onboard[i]?amounts[i]:0)}/{amounts[i]}";
            }
            RebuildHud.Freight(CanDrive,CanDrive?Deliveries:Loaded,
                CanDrive?$"Delivered    {received} / {total}":$"Materials    {units} / {total}",rows,status,tint);
        }
        if(CanDrive)Map(stop);
        if(lift.Busy)return;
        int near=Nearest();
        string prompt=CanDrive ? (Parked ? (truck.Driving?"[E] Exit, then unload at the rear":AtRear?"[E] Unload "+names[stop]:"Walk to the back of the truck") :
            truck.Driving?"Park in any marked bay":"Enter the truck") :
            carrying<0 ? (near<0?"Collect a package from the pallets":$"[E] Pick up {names[near]}") :
            AtRear?"[E] Load "+names[carrying]:"Carry "+names[carrying]+" to the rear";
        GUI.Box(new Rect(Screen.width/2-190,Screen.height-104,380,33),prompt);
        bool route=CanDrive && truck.Driving;
        var target=CanDrive ? (route?bays[stop]:Parked?Rear:transform.position) :
            carrying>=0?Rear:Origin(near>=0?near:System.Array.IndexOf(onboard,false));
        var point=truck.follow.GetComponent<Camera>().WorldToScreenPoint(target+Vector3.up*1.55f);
        string marker=route?$"<color=#{colors[stop]}>{places[stop]}</color>":CanDrive?(Parked?"UNLOAD":"TRUCK"):carrying>=0?"LOAD":"PICKUP";
        var box=new Rect(Mathf.Clamp(point.x-118,8,Screen.width-244),Mathf.Clamp(Screen.height-point.y,8,Screen.height-150),236,29);
        if(route){box.x=Screen.width/2-118;box.y=18;}
        RectFill(box,Navy);
        GUI.Label(box,$"{marker}  {Distance(route?transform.position:Player,target):0} m",center);
    }
}







