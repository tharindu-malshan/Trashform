using UnityEngine;
using System.Collections.Generic;

public sealed class DrainCleaning : MonoBehaviour
{
    public const int Count=3;
    sealed class Site {
        public Transform root,water,bin;
        public readonly Transform[] foam=new Transform[24];
        public readonly List<Transform> litter=new();
        public int number,total;
        public bool cleared;
        public Vector3 Point=>root.position;
    }
    readonly Site[] sites=new Site[Count];
    readonly Dictionary<string,Material> paints=new();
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
        // All three curb lanes are on the continuous road bed at y = 0.1.
        var origins=new[]{new Vector3(13,.125f,-2.65f),new Vector3(-14,.125f,29.35f),new Vector3(-18,.125f,-34.65f)};
        for(int i=0;i<Count;i++){
            Vector3 point=origins[i];
            for(int j=0;j<8;j++){
                var candidate=origins[i]+Vector3.right*(j%2==0?1:-1)*((j+1)/2)*1.65f;
                bool free=true;
                foreach(Transform item in score.wasteParent)
                    if(Vector3.Distance(item.position,candidate)<2.4f){free=false;break;}
                if(free){point=candidate;break;}
            }
            sites[i]=Build(point,i);
        }
    }
    static Transform Group(Transform parent,string id,Vector3 pos){
        var t=new GameObject(id).transform;
        t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    Transform Part(Transform parent,string id,Vector3 pos,Vector3 size,string hex,PrimitiveType shape=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(shape);
        o.name=id;
        var collider=o.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        var t=o.transform;t.SetParent(parent,false);t.localPosition=pos;t.localScale=size;
        if(!paints.TryGetValue(hex,out var mat)){
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};
            mat.SetFloat("_Smoothness",id=="Water"?.91f:.29f);
            paints.Add(hex,mat);
        }
        o.GetComponent<Renderer>().sharedMaterial=mat;
        return t;
    }
    Site Build(Vector3 point,int index){
        var site=new Site{number=index+1,total=5+index};
        var root=site.root=Group(null,"Storm drain "+site.number,point);
        site.water=Group(root,"Runoff",Vector3.zero);
        for(int i=0;i<9;i++){
            float a=i*2.4f;
            Part(site.water,"Water",new Vector3(Mathf.Cos(a)*.48f,i*.001f,Mathf.Sin(a)*.33f),
                new Vector3(2.02f+.27f*Mathf.Sin(a),.014f,1.43f),"276476",PrimitiveType.Cylinder);
        }
        for(int i=0;i<18;i++){
            float a=i*2.4f;
            Part(site.water,"Current",new Vector3(Mathf.Cos(a)*(1.08f+.1f*(i%3)),.027f,Mathf.Sin(a)*.87f),
                new Vector3(.11f+.043f*(i%4),.006f,.021f),"89CDD2",PrimitiveType.Sphere).localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
        }
        Part(root,"Cast iron",Vector3.up*.035f,new Vector3(1.66f,.055f,1.2f),"384652");
        Part(root,"Channel",Vector3.up*.064f,new Vector3(1.49f,.01f,1.04f),"091723");
        for(int k=-6;k<=6;k++)Part(root,"Grate",new Vector3(k*.112f,.079f,0),new Vector3(.06f,.03f,1.045f),"627582");
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            Part(root,"Bolt",new Vector3(x*.783f,.071f,z*.55f),new Vector3(.055f,.009f,.055f),"B2B5AA",PrimitiveType.Cylinder);
        Vector2[] spots={new(-.48f,.28f),new(.02f,.32f),new(.51f,.25f),new(-.49f,-.23f),new(.03f,-.21f),new(.52f,-.29f),new(.25f,.05f)};
        for(int i=0;i<site.total;i++){
            var spot=spots[(i+index)%site.total];
            var item=Group(root,"Blockage",new Vector3(spot.x,.17f,spot.y));
            item.localRotation=Quaternion.Euler(0,(i*47+index*24)%115-57,0);
            site.litter.Add(item);
            switch((i+index)%3){
                case 0:
                    Part(item,"Bottle",Vector3.zero,new Vector3(.148f,.143f,.148f),"4FBADC",PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
                    Part(item,"Label",Vector3.zero,new Vector3(.153f,.055f,.153f),"ECFAEE",PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
                    Part(item,"Neck",Vector3.right*.16f,new Vector3(.074f,.079f,.079f),"69C9F1");
                    Part(item,"Cap",Vector3.right*.21f,new Vector3(.047f,.09f,.09f),"1859B9");
                    break;
                case 1:
                    Part(item,"Leaf",Vector3.down*.042f,new Vector3(.37f,.05f,.21f),i%2==0?"D18D28":"93AC36",PrimitiveType.Sphere);
                    Part(item,"Stem",new Vector3(-.044f,-.015f,0),new Vector3(.32f,.012f,.012f),"735323");
                    for(int j=-1;j<=1;j++)foreach(int s in new[]{-1,1})
                        Part(item,"Vein",new Vector3(j*.058f,-.018f,s*.036f),new Vector3(.091f,.01f,.008f),"84602E").localRotation=Quaternion.Euler(0,-s*41,0);
                    break;
                default:
                    Part(item,"Wrapper",Vector3.zero,new Vector3(.27f,.061f,.19f),"E35635");
                    Part(item,"Stripe",Vector3.up*.033f,new Vector3(.097f,.008f,.19f),"FFD561");
                    foreach(int sign in new[]{-1,1})Part(item,"Crimp",Vector3.right*sign*.148f,new Vector3(.032f,.025f,.215f),"F5C19B");
                    break;
            }
        }
        for(int i=0;i<site.foam.Length;i++){
            var bead=site.foam[i]=Part(root,"Foam",Vector3.zero,Vector3.one*.038f,"ACE6EC",PrimitiveType.Sphere);
            bead.gameObject.SetActive(false);
        }
        var bin=site.bin=Group(root,"Collection tub",new Vector3(1.31f,.04f,0));
        Part(bin,"Tub",Vector3.zero,new Vector3(.67f,.07f,.86f),"0D343C");
        foreach(int s in new[]{-1,1}){
            Part(bin,"Rim",Vector3.right*s*.32f+Vector3.up*.1f,new Vector3(.046f,.2f,.86f),"21C997");
            Part(bin,"Rim",Vector3.forward*s*.41f+Vector3.up*.1f,new Vector3(.67f,.2f,.046f),"21C997");
        }
        bin.gameObject.SetActive(false);
        return site;
    }

    void Update(){
        if(current!=null){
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
                    current.cleared=true;Cleared++;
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
        var ray=cam.ScreenPointToRay(mouse);
        var plane=new Plane(Vector3.up,current.Point+Vector3.up*.34f);
        if(plane.Raycast(ray,out float distance))held.position=ray.GetPoint(distance);
        if(!up)return;
        var bin=current.bin;
        var drop=new Plane(Vector3.up,bin.position+Vector3.up*.1f);
        if(drop.Raycast(ray,out distance)){
            var delta=ray.GetPoint(distance)-bin.position;
            if(Mathf.Abs(delta.x)<.4f && Mathf.Abs(delta.z)<.5f){
                current.litter.Remove(held);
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
        foreach(var mat in paints.Values)Destroy(mat);
    }
}
