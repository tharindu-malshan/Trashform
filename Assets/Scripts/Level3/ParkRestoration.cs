using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering;

[DefaultExecutionOrder(180)]
public sealed partial class ParkRestoration : MonoBehaviour
{
    sealed class Site
    {
        public bool bench;
        public BenchRepair repair;
        public Transform root;
        public BoxCollider box;
        public Renderer[][] groups;
        public int phase;
        public bool done;
        public string Name => bench ? repair.Job : "Dustbin";
        public string Part => BinParts[phase];
    }
    static readonly string[] BinParts={"Wheels","Body","Lid"};
    readonly List<Site> sites=new();
    readonly Dictionary<Renderer,Material> originals=new();
    Material preview;
    RebuildTruck truck;
    Transform stock,block;
    Site active;
    int benches,bins;
    float hold,finishedAt;
    bool carrying,animating;
    public int Completed => benches+bins;
    public bool Carrying => carrying;
    public bool NeedsPointer {
        get {
            if (!Enabled || !carrying || animating) return false;
            var site = active ?? Nearest();
            return site != null && !site.bench && site.phase < 3 && InReach(site);
        }
    }
    public bool Enabled { get; private set; }
    Vector3 Player => truck.driver.transform.position;
    Camera View => truck.follow.GetComponent<Camera>();
    static float Range(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}

    public void Prepare(RebuildTruck vehicle)
    {
        truck=vehicle;
        var park=GameObject.Find("03   Community park").transform;
        preview=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        preview.SetFloat("_Surface",1);
        preview.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        preview.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        preview.SetFloat("_ZWrite",0);
        preview.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        preview.renderQueue=3000;
        preview.color=new Color(.15f,.93f,1,.32f);
        foreach(var t in park.Cast<Transform>().Where(t=>t.name=="ParkBench"||t.name=="Dustbin")
            .OrderBy(t=>t.position.x).ThenBy(t=>t.position.z)){
            bool bench=t.name=="ParkBench";
            if(bench && sites.Count(s=>s.bench)==3)continue;
            var meshes=t.GetComponentsInChildren<Renderer>();
            int Group(Renderer r){
                string n=r.name;
                if(bench)return n.Contains("_Seat")?1:n.Contains("_Back")?2:0;
                return n.Contains("_Body")?1:n.Contains("_Lid")||n.Contains("_Grip")?2:0;
            }
            var site=new Site{root=t,bench=bench,groups=Enumerable.Range(0,3).Select(i=>meshes.Where(r=>Group(r)==i).ToArray()).ToArray()};
            if(bench){
                site.repair=t.gameObject.AddComponent<BenchRepair>();
                site.repair.Damage(sites.Count(s=>s.bench));
            }
            else foreach(var r in meshes){originals[r]=r.sharedMaterial;r.enabled=false;}
            sites.Add(site);
        }
        foreach(Transform t in park){
            if(t.name!="ParkBench footprint"&&t.name!="Dustbin footprint")continue;
            var match=sites.FirstOrDefault(s=>Range(s.root.position,t.position)<.3f);
            if(match!=null){match.box=t.GetComponent<BoxCollider>();match.box.enabled=match.bench;}
        }
    }

    public void Begin(Transform plastic)
    {
        stock=plastic;
        Enabled=true;
        foreach(var r in originals.Keys){r.sharedMaterial=preview;r.enabled=true;r.shadowCastingMode=ShadowCastingMode.Off;}
        pose=truck.driver.GetComponent<PlayerAnimationController>();
        block=new GameObject("Carried recycled brick").transform;
        block.SetParent(truck.driver.transform,false);
        var brick=Instantiate(stock.GetComponentsInChildren<Renderer>()[0],block);
        brick.transform.localPosition=Vector3.zero;
        brick.transform.localRotation=Quaternion.Euler(0,90,0)*brick.transform.localRotation;
        var mesh=brick.GetComponent<MeshFilter>().sharedMesh.bounds;
        brick.transform.localScale=Vector3.one*(.58f/Mathf.Max(mesh.size.x,mesh.size.y,mesh.size.z));
        brick.transform.localPosition-=brick.transform.localRotation*Vector3.Scale(mesh.center,brick.transform.localScale);
        block.gameObject.SetActive(false);
    }

    public bool TryPickup()
    {
        if(!Enabled||Completed==5)return false;
        if(carrying){
            var site=active??Nearest();
            if(site!=null && site.bench && !site.repair.Open && InReach(site)){
                active=site;
                block.gameObject.SetActive(false);
                site.repair.Begin(truck,success=>{
                    if(success)CompleteSite();
                    else block.gameObject.SetActive(true);
                });
            }
            return true;
        }
        if(Range(Player,stock.position)>2.1f)return false;
        carrying=true;CampaignSave.Changed();
        liftTime=0;
        pickupPoint=stock.position+Vector3.up*.35f;
        MissionAudio.Play(MissionAudio.Cue.Pickup,.32f);
        block.gameObject.SetActive(true);
        var bricks=stock.GetComponentsInChildren<Renderer>();
        int remaining=4-Completed;
        for(int i=0;i<bricks.Length;i++)bricks[i].enabled=i<Mathf.CeilToInt(bricks.Length*remaining/5f);
        return true;
    }

    Site Nearest()=>sites.Where(s=>!s.done).OrderBy(s=>Range(Player,s.root.position)).FirstOrDefault();
    Vector3 Focus(Site site){
        var parts=site.groups[site.phase];
        var b=parts[0].bounds;
        foreach(var part in parts)b.Encapsulate(part.bounds);
        return View.WorldToScreenPoint(b.center);
    }
    public Vector3 MapTarget => carrying ? (active??Nearest()).root.position : stock.position;
    bool InReach(Site s)=>Range(Player,s.root.position)<=2.6f && truck.driver.isGrounded;

    public void PlacePart(Vector2 pointer){
        if(!Enabled||!carrying||animating)return;
        var site=active??Nearest();
        if(site==null||site.bench||site.phase>=3||!InReach(site))return;
        var pt=Focus(site);
        if(pt.z<=0||Vector2.Distance(pointer,pt)>45)return;
        active=site;
        MissionAudio.Play(MissionAudio.Cue.Knock,.44f);
        StartCoroutine(Assemble(site.groups[site.phase++]));CampaignSave.Changed();
    }
    System.Collections.IEnumerator Assemble(Renderer[] parts){
        animating=true;
        foreach(var r in parts){r.sharedMaterial=originals[r];r.shadowCastingMode=ShadowCastingMode.On;}
        var scales=parts.Select(r=>r.transform.localScale).ToArray();
        for(float t=0;t<.32f;t+=Time.deltaTime){
            for(int i=0;i<parts.Length;i++)parts[i].transform.localScale=scales[i]*Mathf.SmoothStep(.05f,1,t/.32f);
            yield return null;
        }
        for(int i=0;i<parts.Length;i++)parts[i].transform.localScale=scales[i];
        animating=false;
    }
    public void Fasten(bool pressed,float dt){
        if(active==null||active.phase!=3||animating)return;
        var box=active.box;
        if(!pressed||!InReach(active)){hold=0;return;}
        var delta=Player-box.transform.position;
        if(Mathf.Abs(delta.x)<box.size.x/2+.52f&&Mathf.Abs(delta.z)<box.size.z/2+.52f){hold=0;return;}
        hold+=dt;
        if(hold<1.2f)return;
        box.enabled=true;
        MissionAudio.Play(MissionAudio.Cue.Fasten,.28f);
        CompleteSite();
    }
    void CompleteSite(){
        active.done=true;CampaignSave.Changed();
        if(active.bench)benches++;else bins++;
        active=null;hold=0;carrying=false;
        block.gameObject.SetActive(false);
        if(Completed==5){finishedAt=Time.time;MissionAudio.Play(MissionAudio.Cue.Success,.26f);}
    }

    PlayerAnimationController pose;
    float liftTime;
    Vector3 pickupPoint;
    void LateUpdate(){
        if(!carrying || !block.gameObject.activeSelf || Time.timeScale<=0)return;
        var player=truck.driver.transform;
        liftTime=Mathf.MoveTowards(liftTime,1,Time.deltaTime/.75f);
        float squat=Mathf.Sin(liftTime*Mathf.PI);
        float grip=Mathf.SmoothStep(0,1,Mathf.Min(1,liftTime*2.35f));
        var centre=player.TransformPoint(new Vector3(0,1.22f-.52f*squat,.47f+.19f*squat));
        block.position=Vector3.Lerp(pickupPoint,centre,grip);
        if(pose)pose.PoseCargo(centre,.29f,grip,.92f*squat,4*grip+32*squat);
    }

    void Update(){
        if(!Enabled||!carrying||Time.timeScale<=0)return;
        if(Input.GetMouseButtonDown(0))PlacePart(Input.mousePosition);
        Fasten(Input.GetKey(KeyCode.E),Time.deltaTime);
    }

    GUIStyle text;
    static void Draw(Rect r,Color c){
        var before=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;
    }
    static readonly Color Ink=new Color(.02f,.09f,.16f,.94f), Mint=new Color(.34f,.98f,.74f);
    void OnGUI(){
        if(!Enabled||(active!=null && active.bench && active.repair.Open)||Completed==5&&Time.time-finishedAt>=2)return;
        text??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=15,alignment=TextAnchor.MiddleCenter,richText=true};
        if(Completed==5){RebuildHud.Win(1,Time.time-finishedAt,2);return;}
        RebuildHud.Card(1,Completed,5,$"Benches {benches}/3    Bins {bins}/2    Plastic {5-Completed-(carrying?1:0)}");
        var s=active??Nearest();
        Vector3 target=MapTarget;
        Vector3 from=truck.Driving?truck.transform.position:Player;
        float distance=Range(from,target);
        string hint=truck.Driving?"Drive to Public Park":!carrying?(distance<=2.1f?"[E] Take plastic block":"Go to the plastic pallet"):
            !InReach(s)?"Move closer to the "+s.Name:s.bench?"[E] Repair bench":animating?"Assembling...":s.phase<3?"Left-click the highlighted part":"Stand beside it and hold [E] to fasten";
        var d=target-from;
        string way=(d.z>2?"N":d.z< -2?"S":"")+(d.x>2?"E":d.x< -2?"W":"");
        float x=Screen.width*.5f;
        Draw(new Rect(x-180,Screen.height-111,360,37),Ink);
        GUI.Label(new Rect(x-180,Screen.height-111,360,37),hint,text);
        Draw(new Rect(x-115,15,230,34),Ink);
        GUI.Label(new Rect(x-115,15,230,34),$"{(carrying?s.Name:"Public Park")}    {way}   {distance:0} m",text);
        if(hold>0)Draw(new Rect(x-180,Screen.height-80,360*hold/1.2f,6),Mint);
        bool placing=carrying&&!s.bench&&s.phase<3&&InReach(s)&&!animating;
        var pt=placing?Focus(s):View.WorldToScreenPoint(target+Vector3.up*1.4f);
        if(pt.z<=0||pt.x<0||pt.x>Screen.width||pt.y<0||pt.y>Screen.height)return;
        var rect=new Rect(pt.x-43,Screen.height-pt.y-16,86,32);
        Draw(rect,Ink);GUI.Label(rect,placing?"<color=#57EFBA>"+s.Part+"</color>":carrying?(s.bench?"Repair":s.Name):"Plastic",text);
    }
    void OnDestroy(){if(preview)Destroy(preview);}
}




