using UnityEngine;
using System.Linq;

public sealed partial class WindowRepair : MonoBehaviour
{
    RebuildTruck truck;
    StationRepair station;
    Transform kit, scaffold;
    readonly Transform[] windows=new Transform[5];
    Material glass, masonry;
    bool collected;
    float finished;
    public int Installed {get;private set;}
    public int Remaining {get;private set;}
    public bool Open {get;private set;}
    public bool Complete => Installed==windows.Length;
    public bool Restored => Complete && Time.time-finished>=5;
    bool Available => station && station.Restored && !Complete;
    public Vector3 MapTarget => (collected?scaffold:kit).position;
    Vector3 Delta {
        get {
            var d=(collected?scaffold:kit).position-(truck.Driving?truck.transform:truck.driver.transform).position;
            d.y=0;
            return d;
        }
    }
    bool Near => Delta.magnitude<(collected?3.5f:2.5f);
    public bool Busy => Open || (Available && !truck.Driving && Near);

    public void Setup(RebuildTruck vehicle,StationRepair previous,Transform stock,int count){
        truck=vehicle;
        station=previous;
        kit=stock;
        Remaining=count;
        scaffold=GameObject.Find("Scaffolding").transform;
        var row=scaffold.parent.Cast<Transform>().Where(t=>t.name=="DamagedWindow").OrderBy(t=>t.position.x).ToArray();
        for(int i=0;i<3;i++)windows[i]=row[i];
        for(int i=3;i<5;i++){
            var source=row[(i-3)*2];
            windows[i]=Instantiate(source,source.position+Vector3.up*2.8f,source.rotation,source.parent);
        }
        // The existing facade ends at the lower cornice. Seat the top row in a rooftop extension.
        masonry=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var origin=windows[1].position;
        void Wall(string id,Vector3 offset,Vector3 size,Color color){
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=id;
            part.transform.position=origin+offset;
            part.transform.localScale=size;
            part.transform.SetParent(scaffold.parent,true);
            var renderer=part.GetComponent<Renderer>();
            renderer.sharedMaterial=masonry;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",color);
            renderer.SetPropertyBlock(props);
        }
        var trim=new Color(.33f,.32f,.29f);
        Wall("Upper apartments",new Vector3(0,3.55f,1.32f),new Vector3(7.25f,2.68f,2.45f),new Color(.65f,.60f,.51f));
        Wall("Cornice",new Vector3(0,4.9f,1.28f),new Vector3(7.7f,.24f,2.95f),trim);
        foreach(int side in new[]{-1,1}){
            Wall("Pillar",new Vector3(side*3.42f,3.54f,.05f),new Vector3(.22f,2.56f,.21f),trim);
            Wall("Window ledge",new Vector3(side*2.05f,2.76f,0),new Vector3(2.05f,.12f,.4f),trim);
        }
        for(int slat=0;slat<6;slat++)
            Wall("Vent",new Vector3(0,3.28f+slat*.115f,.04f),new Vector3(.85f,.075f,.15f),trim);
        glass=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        glass.color=new Color(.16f,.68f,.87f);
        glass.SetFloat("_Smoothness",.85f);
        brush=Tool("GlazingBrush");
        driver=Tool("GlazingDriver");
    }

    public bool Use(){
        if(!Busy)return false;
        if(Open)return true;
        if(!collected){
            if(Remaining<5)return false;
            kit.gameObject.SetActive(false);
            MissionAudio.Play(MissionAudio.Cue.Pickup,.32f);
            collected=true;CampaignSave.Changed();
        }else{
            Open=true;
            cam=truck.follow.GetComponent<Camera>();
            truck.follow.enabled=false;
            home=cam.transform.position;
            homeRotation=cam.transform.rotation;
            oldClip=cam.nearClipPlane;
            oldTime=Time.timeScale;
            Time.timeScale=0;
            hidden=scaffold.GetComponentsInChildren<Renderer>().Concat(truck.driver.GetComponentsInChildren<Renderer>())
                .Concat(FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Select(t=>t.GetComponent<Renderer>())).Where(r=>r.enabled).ToArray();
            foreach(var r in hidden)r.enabled=false;
            if(!prepared)Prepare();
            Travel();
        }
        return true;
    }

    enum Task { Remove, Clean, Fit, Secure }
    Task task;
    Camera cam;
    Renderer[] hidden;
    Vector3 home,from,goal,lastPoint,grab;
    Quaternion homeRotation,fromRotation;
    float oldTime,travel,oldClip,travelClip,goalClip;
    bool animating;
    bool prepared,drag,leaving;
    Transform pane,brush,driver;
    readonly System.Collections.Generic.List<Transform> targets=new();
    Vector3 Centre=>windows[Installed].position+Vector3.up*.77f;
    Vector3 Tray=>Centre+new Vector3(Mathf.Min(1.28f,cam.aspect*.96f),-.34f,-.19f);
    bool Ready=>Open && !leaving && travel>=1 && !animating;
    static readonly Color Steel=new Color(.74f,.82f,.85f);
    static readonly Color Ink=new Color(.045f,.11f,.15f);

    void Paint(Renderer r,Color c){
        r.sharedMaterial=masonry;
        var props=new MaterialPropertyBlock();
        props.SetColor("_BaseColor",c);
        r.SetPropertyBlock(props);
    }
    Transform Part(string id,Vector3 offset,Vector3 size,Color color,PrimitiveType kind=PrimitiveType.Cube){
        var obj=GameObject.CreatePrimitive(kind);
        obj.name=id;
        obj.GetComponent<Collider>().enabled=false;
        obj.transform.position=Centre+offset;
        obj.transform.localScale=size;
        obj.transform.SetParent(windows[Installed],true);
        Paint(obj.GetComponent<Renderer>(),color);
        return obj.transform;
    }
    Transform Tool(string id){
        var tool=Instantiate(Resources.Load<GameObject>(id)).transform;
        tool.localScale*=1.4f;
        foreach(var r in tool.GetComponentsInChildren<Renderer>()){
            string n=r.name.Split('.')[0];
            Paint(r,n switch {
                "Fibre"=>new Color(.87f,.68f,.4f),
                "Steel"=>Steel,
                "Band" or "Handle"=>new Color(1,.55f,.07f),
                _=>Ink
            });
        }
        tool.gameObject.SetActive(false);
        return tool;
    }
    void Prepare(){
        prepared=true;
        var frame=windows[Installed];
        foreach(var r in frame.GetComponentsInChildren<Renderer>()){
            if(r.name.Contains("_Shard") || r.name.Contains("_Pane")){
                if(Installed==0 || Installed==2 || Installed==4){
                    Paint(r,new Color(.29f,.62f,.73f));
                    targets.Add(r.transform);
                }else r.enabled=false;
            }
        }
        Part("Interior",Vector3.forward*.055f,new Vector3(1.61f,1.41f,.02f),Ink);
        if(targets.Count>0)task=Task.Remove;
        else BeginCleaning();
    }
    void BeginCleaning(){
        if(Installed!=1 && Installed!=2 && Installed!=4){BeginFit();return;}
        task=Task.Clean;
        foreach(int side in new[]{-1,1}){
            foreach(float y in new[]{-.41f,.36f}){
                var spot=Part("Grime",new Vector3(side*.84f,y,-.082f),new Vector3(.094f,.23f,.008f),new Color(.43f,.23f,.09f),PrimitiveType.Sphere);
                targets.Add(spot);
                for(int i=-2;i<=2;i++){
                    var fleck=Part("Dust",spot.position-Centre+new Vector3(.035f*Mathf.Sin(i*3.8f),i*.046f,-.01f),new Vector3(.041f,.054f,.007f),new Color(.49f,.28f,.12f),PrimitiveType.Sphere);
                    fleck.SetParent(spot,true);
                }
            }
        }
    }
    void BeginFit(){
        task=Task.Fit;
        pane=Part("Recycled glazing",Vector3.zero,Vector3.one,Color.white);
        var surface=pane.GetComponent<Renderer>();
        surface.SetPropertyBlock(null);
        surface.sharedMaterial=glass;
        ResetPane();
    }
    void ResetPane(){
        pane.position=Tray;
        pane.localScale=Vector3.one;
        Vector3 size=pane.lossyScale;
        pane.localScale=new Vector3(1.59f/size.x,1.39f/size.y,.025f/size.z)*.26f;
    }
    void Fit(){
        MissionAudio.Play(MissionAudio.Cue.Glaze,.42f);
        pane.position=Centre+Vector3.back*.019f;
        pane.localScale/=.26f;
        // Thin reflected highlights on the two panes.
        foreach(int side in new[]{-1,1}){
            foreach(float shift in new[]{0f,.09f}){
                var shine=Part("Reflection",new Vector3(side*.42f+shift,.16f,-.035f),new Vector3(shift==0?.034f:.012f,.71f,.003f),new Color(.52f,.84f,.94f));
                shine.rotation=Quaternion.Euler(0,0,-26);
            }
        }
        if(Installed<3){Done();return;}
        CampaignSave.Changed();
        task=Task.Secure;
        foreach(int side in new[]{-1,1})foreach(int top in new[]{-1,1}){
            var offset=new Vector3(side*.802f,top*.685f,-.11f);
            Part("Corner plate",offset,new Vector3(.15f,.15f,.024f),Steel);
            var screw=Part("Screw",offset+Vector3.back*.028f,new Vector3(.09f,.09f,.035f),Ink,PrimitiveType.Sphere);
            var slot=Part("Slot",offset+Vector3.back*.047f,new Vector3(.063f,.013f,.004f),Steel);
            slot.SetParent(screw,true);
            targets.Add(screw);
        }
    }
    void Done(){
        Installed++;CampaignSave.Changed();
        Remaining--;
        prepared=false;
        if(Complete){finished=Time.time;MissionAudio.Play(MissionAudio.Cue.Success,.22f);}
        Travel();
    }
    void Travel(){
        travel=0;
        from=cam.transform.position;fromRotation=cam.transform.rotation;
        leaving=Complete;
        float distance=.15f+Mathf.Max(1.19f,1.68f/cam.aspect)/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        // Keep the existing balcony rail behind the working plane.
        travelClip=cam.nearClipPlane;
        goalClip=leaving?oldClip:Mathf.Max(.03f,distance-.26f);
        goal=leaving?home:Centre+Vector3.back*distance;
    }
    void Update(){
        if(!Open)return;
        if(!animating && Input.GetKeyDown(KeyCode.Escape)){Close();return;}
        if(travel<1){
            travel=Mathf.Min(1,travel+Time.unscaledDeltaTime);
            float t=Mathf.SmoothStep(0,1,travel);
            cam.nearClipPlane=Mathf.Lerp(travelClip,goalClip,t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(from,goal,t),Quaternion.Slerp(fromRotation,leaving?homeRotation:Quaternion.identity,t));
            if(travel>=1){
                if(leaving){Close();return;}
                if(!prepared)Prepare();
            }
            return;
        }
        if(animating)return;
        Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),Input.GetMouseButtonUp(0));
    }
    Vector3 Project(Vector2 pixel,float z){
        var ray=cam.ScreenPointToRay(pixel);
        return ray.GetPoint((z-ray.origin.z)/ray.direction.z);
    }
    public void Pointer(Vector2 pixel,bool down,bool held,bool up){
        if(!Ready)return;
        var ray=cam.ScreenPointToRay(pixel);
        if(task==Task.Fit){
            var pos=Project(pixel,Tray.z);
            if(down && pane.GetComponent<Renderer>().bounds.IntersectRay(ray)){drag=true;grab=pos-pane.position;}
            if(!drag)return;
            pane.position=pos-grab;
            float d=Vector2.Distance(pane.position,Centre);
            if(!up)return;
            drag=false;
            if(d<.32f)Fit();else ResetPane();
            return;
        }
        var point=Project(pixel,Centre.z-.09f);
        if(task==Task.Clean){
            if(down || !brush.gameObject.activeSelf)lastPoint=point;
            if(!held){brush.gameObject.SetActive(false);return;}
            brush.gameObject.SetActive(true);
            brush.SetPositionAndRotation(point+Vector3.back*.075f,Quaternion.Euler(0,0,32));
            if((point-lastPoint).sqrMagnitude<.0001f)return;
            MissionAudio.Play(MissionAudio.Cue.Brush,.18f);
            for(int i=targets.Count-1;i>=0;i--){
                var p=targets[i].position;
                var path=point-lastPoint;
                float t=Mathf.Clamp01(Vector3.Dot(p-lastPoint,path)/Mathf.Max(.0001f,path.sqrMagnitude));
                if(Vector3.Distance(p,lastPoint+path*t)>.15f)continue;
                Destroy(targets[i].gameObject);targets.RemoveAt(i);CampaignSave.Changed();
            }
            lastPoint=point;
            if(targets.Count==0){brush.gameObject.SetActive(false);BeginFit();}
            return;
        }
        if(!down)return;
        foreach(var obj in targets){
            var bounds=obj.GetComponent<Renderer>().bounds;
            bounds.Expand(task==Task.Secure ? .12f : .015f);
            if(!bounds.IntersectRay(ray))continue;
            targets.Remove(obj);
            if(task==Task.Secure){MissionAudio.Play(MissionAudio.Cue.Fasten,.28f);}else{MissionAudio.Play(MissionAudio.Cue.Shard,.36f);}
            StartCoroutine(Animate(obj,task==Task.Secure));
            break;
        }
    }
    System.Collections.IEnumerator Animate(Transform obj,bool screw){
        animating=true;
        var start=obj.position;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime*2.5f){
            if(screw){
                driver.gameObject.SetActive(Open);
                driver.SetPositionAndRotation(start+Vector3.back*.04f,Quaternion.Euler(0,0,start.y<Centre.y?145:35)*Quaternion.Euler(4,0,0)*Quaternion.Euler(0,540*t,0));
                obj.rotation=Quaternion.Euler(0,0,540*t);
            }else{
                obj.position=start+Vector3.down*(2.2f*t*t)+Vector3.back*(t*.12f);
                obj.Rotate(0,0,Time.unscaledDeltaTime*75);
            }
            yield return null;
        }
        if(screw){
            driver.gameObject.SetActive(false);
            Paint(obj.GetComponent<Renderer>(),new Color(.06f,.62f,.43f));
        }else Destroy(obj.gameObject);
        animating=false;CampaignSave.Changed();
        if(targets.Count>0)yield break;
        if(screw)Done();else BeginCleaning();
    }
    public void Close(){
        if(!Open)return;
        if(drag)ResetPane();
        drag=false;
        brush.gameObject.SetActive(false);driver.gameObject.SetActive(false);
        cam.nearClipPlane=oldClip;
        cam.transform.SetPositionAndRotation(home,homeRotation);
        truck.follow.enabled=true;
        foreach(var r in hidden)if(r)r.enabled=true;
        Time.timeScale=oldTime;
        Open=false;
    }
    void OnDisable()=>Close();
    void OnDestroy(){
        if(brush)Destroy(brush.gameObject);
        if(driver)Destroy(driver.gameObject);
        if(glass)Destroy(glass);if(masonry)Destroy(masonry);
    }
    static readonly Color Navy=new Color(.025f,.085f,.14f,.96f);
    static void Box(float x,float y,float w,float h,Color c,string text=""){
        var rect=new Rect(x,y,w,h);
        var old=GUI.color;
        GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        if(text.Length>0)GUI.Label(rect,text,new GUIStyle(GUI.skin.label){
            alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=16,normal={textColor=Color.white}});
    }
    void OnGUI(){
        if(Open){DrawRepair();return;}
        if(Complete){RebuildHud.Win(4,Time.time-finished,5);return;}
        if(!Available)return;
        RebuildHud.Card(4,Installed,5,$"Windows repaired    Glass {Remaining}");
        string action=collected?"Repair at scaffold":"Collect glass kit";
        var d=Delta;
        string dir=(d.z>1?"N":d.z< -1?"S":"")+(d.x>1?"E":d.x< -1?"W":"");
        Box(Screen.width/2-195,Screen.height-106,390,38,Navy,Near?(truck.Driving?"Exit the truck":"[E]  "+action):$"{action}    {dir}    {d.magnitude:0} m");
        var pt=truck.follow.GetComponent<Camera>().WorldToScreenPoint((collected?scaffold:kit).position+Vector3.up*3);
        if(pt.z>0 && pt.y>150 && pt.y<Screen.height-30 && pt.x>98 && pt.x<Screen.width-98)
            Box(pt.x-98,Screen.height-pt.y-17,196,34,Navy,action);
    }

    void DrawRepair(){
        if(!Ready)return;
        string hint=task switch {
            Task.Remove=>$"Click each old glass piece   •   {targets.Count} left",
            Task.Clean=>$"Hold left click and brush the brown marks   •   {targets.Count} left",
            Task.Fit=>"Drag the blue panel from the right into the centre",
            _=>$"Click each corner screw to tighten it   •   {targets.Count} left"
        };
        Box(Screen.width/2-202,10,404,34,Navy,$"<color=#57EFBA>WINDOW  0{Installed+1} / 05</color>     Glass  {Remaining}     [Esc] Leave");
        Box(Screen.width/2-247,Screen.height-46,494,36,Navy,hint);
        if(task==Task.Fit){
            var pt=cam.WorldToScreenPoint(pane.position);
            Box(pt.x-62,Screen.height-pt.y+Screen.height*.105f,124,26,Navy,drag?(Vector2.Distance(pane.position,Centre)<.32f?"Release here":"Move to centre"):"New glass");
        }
    }
}




