using UnityEngine;
using System.Collections.Generic;

// The final shift uses the four actual output meshes produced by RecyclingStation.
public sealed partial class ForkliftDelivery : MonoBehaviour
{
    const float Reach = 1.64f;
    const float TravelHeight = .43f;
    const float ClearHeight = .085f;
    const float DockRadius = .88f;
    readonly Transform[] loads = new Transform[4];
    readonly Vector3[] bays = new Vector3[4];
    readonly bool[] done = new bool[4];
    readonly Renderer[][] marks = new Renderer[4][];
    readonly string[] names = new string[4];
    readonly List<Transform> wheels = new();
    readonly Dictionary<string, Material> materials = new();
    readonly Collider[] contacts = new Collider[48];
    WasteSortingManager manager;
    FactoryEntrance gate;
    Transform lift, forks;
    BoxCollider body;
    CharacterController player;
    AudioSource engine, reverse, effects;
    Camera view;
    int cargo = -1;
    float speed, height, noticeUntil;
    string notice;
    public bool Driving { get; private set; }
    public int Delivered { get; private set; }
    public string Status(int i) => done[i] ? "Done" : i==cargo ? "On forks" : "Ready";
    Vector3 Centre => lift.position+lift.forward*Reach;
    static float Distance(Vector3 a,Vector3 b) => Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
    bool Near => Distance(player.transform.position,lift.position)<2.35f;
    bool InBay => cargo>=0 && Distance(Centre,bays[cargo])<=DockRadius;
    bool CanDrop => InBay && Distance(lift.position,bays[cargo])>=1.84f;

    internal void Park(FactoryEntrance entrance)
    {
        enabled=false;
        gate=entrance;
        player=gate.player.GetComponent<CharacterController>();
        view=Camera.main;
        lift=new GameObject("Delivery forklift").transform;
        lift.SetParent(transform.parent,true);
        BuildVehicle();
        lift.position=new Vector3(0,.25f,11.35f);
        engine=Channel("Diesel",.13f);
        reverse=Channel("Reverse",.08f);
        effects=lift.gameObject.AddComponent<AudioSource>();
    }

    internal void Begin(WasteSortingManager owner,RecyclingStation[] stations)
    {
        manager=owner;
        manager.ClearLoadingLane();
        for(int i=0;i<4;i++)Stage(i,stations[i]);
        enabled=true;
        manager.Sounds.Play("Correct");
    }

    AudioSource Channel(string clip,float volume)
    {
        var channel=lift.gameObject.AddComponent<AudioSource>();
        channel.clip=Resources.Load<AudioClip>("Level3/"+clip);
        channel.loop=true;
        channel.playOnAwake=false;
        channel.volume=volume;
        return channel;
    }

    void Play(string clip,float volume=.35f)
    {
        var sound=Resources.Load<AudioClip>("Level3/"+clip);
        if(sound)effects.PlayOneShot(sound,volume);
    }

    Material Paint(string id)
    {
        if(materials.TryGetValue(id,out var mat))return mat;
        Color c=id switch {
            "Safety"=>new Color(1,.57f,.035f),
            "Rim"=>new Color(.46f,.54f,.62f),
            "Lamp"=>new Color(1,.94f,.68f),
            "Wood"=>new Color(.69f,.45f,.24f),
            "Delivered"=>new Color(.06f,.93f,.53f),
            _=>new Color(.075f,.11f,.14f)
        };
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")){color=c};
        if(id=="Delivered" || id=="Safety" || id=="Lamp"){
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",c*(id=="Safety"?.23f:.65f));
        }
        materials.Add(id,mat);
        return mat;
    }

    static Bounds BoundsOf(Transform root)
    {
        var pieces=root.GetComponentsInChildren<Renderer>();
        var bounds=pieces[0].bounds;
        foreach(var piece in pieces)bounds.Encapsulate(piece.bounds);
        return bounds;
    }

    void BuildVehicle()
    {
        var model=Instantiate(Resources.Load<GameObject>("Forklift/YardLift"),lift).transform;
        foreach(var r in model.GetComponentsInChildren<Renderer>()){
            var id=r.name.StartsWith("Wheel") ? (r.bounds.size.y<.65f?"Rim":"Coal") :
                r.name.StartsWith("Fork") ? "Rim" :
                r.name.StartsWith("Headlight") || r.name.StartsWith("RearLight") ? "Lamp" :
                r.name=="Chassis1" || r.name=="Chassis20" || r.name=="Chassis21" ? "Safety":"Coal";
            r.sharedMaterial=Paint(id);
            if(r.name.StartsWith("Wheel"))wheels.Add(r.transform);
        }
        // Centre the wheelbase. FBX axis conversion may invert the mast direction.
        Vector3 Hub(){
            Vector3 sum=Vector3.zero;
            foreach(var wheel in wheels)sum+=wheel.position;
            return sum/wheels.Count;
        }
        var blade=model.Find("Fork11");
        if(blade.position.z<Hub().z)model.Rotate(Vector3.up,180,Space.World);
        model.localScale*=1.4f/BoundsOf(model).size.x;
        var centre=Hub();
        centre.y=BoundsOf(model).min.y;
        model.position-=centre;
        forks=new GameObject("Hydraulic carriage").transform;
        forks.SetParent(lift,false);
        foreach(var r in model.GetComponentsInChildren<Renderer>())
            if(r.name.StartsWith("Fork"))r.transform.SetParent(forks,true);
        body=lift.gameObject.AddComponent<BoxCollider>();
        body.center=new Vector3(0,1,0);
        body.size=new Vector3(1.36f,1.96f,1.86f);
    }

    void Stage(int i,RecyclingStation station)
    {
        names[i]=station.MaterialName;
        var pallet=new GameObject(names[i]+" pallet").transform;
        pallet.SetParent(transform.parent,true);
        loads[i]=pallet;
        var wood=Instantiate(Resources.Load<GameObject>("Forklift/LoadPallet"),pallet).transform;
        foreach(var r in wood.GetComponentsInChildren<Renderer>())r.sharedMaterial=Paint("Wood");
        wood.localScale*=1.48f/BoundsOf(wood).size.x;
        var board=BoundsOf(wood);
        wood.position-=new Vector3(board.center.x,board.min.y,board.center.z);
        var product=station.Output;
        product.SetParent(pallet,true);
        var box=BoundsOf(product);
        product.localScale*=Mathf.Min(1.34f/box.size.x,1.17f/box.size.z,1.34f/box.size.y);
        box=BoundsOf(product);
        product.position+=new Vector3(-box.center.x,board.size.y-box.min.y,-box.center.z);
        // Two staging rows beside the central drive aisle, clear of both machine rails.
        pallet.SetPositionAndRotation(new Vector3(i%2==0?-3.45f:3.45f,.08f,i<2?34.65f:26.8f),Quaternion.Euler(0,i%2==0?-90:90,0));
        var solid=pallet.gameObject.AddComponent<BoxCollider>();
        solid.center=Vector3.up*.48f;
        solid.size=new Vector3(1.45f,.94f,1.3f);
        bays[i]=new Vector3(-3.6f+i*2.55f,.11f,8.4f);
        var zone=new GameObject("Loading bay "+(i+1)+" - "+names[i]).transform;
        zone.position=bays[i];
        zone.SetParent(transform.parent,true);
        marks[i]=new Renderer[4];
        for(int side=0;side<4;side++){
            var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name="Bay marking";
            strip.GetComponent<Collider>().enabled=false;
            strip.transform.SetParent(zone,false);
            strip.transform.localPosition=Quaternion.Euler(0,side*90,0)*Vector3.forward*1.04f;
            strip.transform.localScale=side%2==0?new Vector3(2.17f,.022f,.09f):new Vector3(.09f,.022f,2.17f);
            marks[i][side]=strip.GetComponent<Renderer>();
            marks[i][side].sharedMaterial=Paint("Safety");
        }
    }

    void Update()
    {
        if(manager.GameEnded || Time.timeScale<=0)return;
        if(Input.GetKeyDown(KeyCode.E))Use();
        if(!Driving)return;
        Drive(Input.GetAxisRaw("Vertical"),Input.GetAxisRaw("Horizontal"),Input.GetKey(KeyCode.Space),Time.deltaTime);
        bool raise=Input.GetKey(KeyCode.R), lower=Input.GetKey(KeyCode.F);
        // Finish securing a load even after a quick tap on R.
        Hydraulics(raise || (cargo>=0 && !lower && height<TravelHeight),lower,Time.deltaTime);
    }

    void Say(string message){notice=message;noticeUntil=Time.time+1.4f;}

    void Use()
    {
        if(!enabled || !manager || Time.timeScale<=0 || manager.GameEnded)return;
        if(!Driving){
            if(!Near)return;
            Driving=true;
            gate.follow.enabled=false;
            player.gameObject.SetActive(false);
            player.transform.position=lift.position;
            body.enabled=false;
            engine.Play();
            Play("Start");
            return;
        }
        speed=0;
        foreach(Vector3 dir in new[]{lift.right,-lift.right,-lift.forward}){
            var p=lift.position+dir*1.65f;
            if(!Physics.Raycast(p+Vector3.up*1.15f,Vector3.down,out var hit,1.5f,~0,QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(hit.point.y-p.y)>.3f)continue;
            p=hit.point+Vector3.up*.08f;
            if(Physics.CheckCapsule(p+Vector3.up*player.radius,p+Vector3.up*(player.height-player.radius),player.radius,~0,QueryTriggerInteraction.Ignore))continue;
            player.transform.position=p;
            player.gameObject.SetActive(true);
            body.enabled=true;
            gate.follow.enabled=true;
            Driving=false;
            engine.Stop();
            reverse.Stop();
            Play("Door");
            return;
        }
        Say("Move into an open space to exit");
    }

    void LateUpdate()
    {
        if(!Driving || manager.GameEnded || Time.timeScale<=0)return;
        var focus=lift.position+lift.forward*.95f;
        view.transform.position=focus+Vector3.up*6.3f-lift.forward*4.65f;
        view.transform.LookAt(focus+Vector3.up*.35f);
    }

    bool Blocked(Vector3 p,Quaternion rot)
    {
        if(p.x < -5.65f || p.x>7.2f || p.z<5.7f || p.z>36.35f)return true;
        // The floor and painted sorting pads are below the collision volume.
        if(Physics.CheckBox(p+Vector3.up*1.16f,new Vector3(.65f,.92f,.91f),rot,~0,QueryTriggerInteraction.Ignore))return true;
        var forkPoint=p+rot*Vector3.forward*Reach;
        var half=cargo<0?new Vector3(.42f,.21f,.54f):new Vector3(.71f,.5f,.64f);
        int n=Physics.OverlapBoxNonAlloc(forkPoint+Vector3.up*(.53f+height),half,contacts,rot,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            bool pallet=false;
            for(int j=0;j<4;j++)if(contacts[i].transform==loads[j])pallet=true;
            if(!pallet || cargo>=0)return true;
        }
        return false;
    }

    void Drive(float throttle,float turn,bool brake,float dt)
    {
        if(!Driving || Time.timeScale<=0)return;
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.02f));
        dt/=steps;
        for(int i=0;i<steps;i++){
            speed=Mathf.MoveTowards(speed,brake?0:throttle*(cargo<0?5:3.8f),dt*(brake?26:10));
            float yaw=lift.eulerAngles.y;
            float target=Mathf.Round(yaw/90f)*90f;
            // Ease into the axis of the aisle when steering is released near a right angle.
            if(Mathf.Abs(turn)<.01f && Mathf.Abs(Mathf.DeltaAngle(yaw,target))<8)
                yaw=Mathf.MoveTowardsAngle(yaw,target,70*dt);
            else yaw+=turn*92*dt;
            var rot=Quaternion.Euler(0,yaw,0);
            float travel=speed*dt;
            var p=lift.position+rot*Vector3.forward*travel;
            if(Blocked(p,rot)){
                // Permit backing away when steering would clip a rail.
                rot=lift.rotation;
                p=lift.position+lift.forward*travel;
                if(Blocked(p,rot)){speed=0;break;}
            }
            // Follow the raised yellow apron between the yard and the freight door.
            float apron = Mathf.Clamp01((1.5f-Mathf.Abs(p.z-12.05f))/.5f)
                        * Mathf.Clamp01((4.5f-Mathf.Abs(p.x))/.5f);
            p.y=Mathf.Lerp(.08f,.25f,apron);
            lift.SetPositionAndRotation(p,rot);
            foreach(var wheel in wheels)wheel.Rotate(lift.right,travel/.27f*Mathf.Rad2Deg,Space.World);
        }
        player.transform.position=lift.position;
        engine.pitch=.88f+.105f*Mathf.Abs(speed);
        if(speed<-.25f){if(!reverse.isPlaying)reverse.Play();}
        else reverse.Stop();
    }

    int Aligned()
    {
        for(int i=0;i<4;i++){
            if(done[i])continue;
            var offset=lift.InverseTransformPoint(loads[i].position);
            if(Mathf.Abs(offset.x)<.38f && Mathf.Abs(offset.z-Reach)<.43f &&
                Mathf.Abs(Vector3.Dot(lift.forward,loads[i].forward))>.9f)return i;
        }
        return -1;
    }

    void Hydraulics(bool raise,bool lower,float dt)
    {
        if(!Driving || Time.timeScale<=0 || raise==lower)return;
        if(raise && cargo<0){
            int i=Aligned();
            if(i<0 || height>ClearHeight){
                height=Mathf.MoveTowards(height,TravelHeight,dt*.78f);
                forks.localPosition=Vector3.up*height;
                Say("Lower forks and line up with a pallet");return;
            }
            if(Mathf.Abs(speed)>.35f){Say("Brake before lifting");return;}
            cargo=i;CampaignSave.Changed();
            loads[i].GetComponent<BoxCollider>().enabled=false;
            loads[i].SetParent(lift,true);
            loads[i].localRotation=Quaternion.identity;
            Play("Load");
            noticeUntil=0;
        }
        if(lower && cargo>=0 && (!CanDrop || Mathf.Abs(speed)>.35f)){
            Say(InBay && !CanDrop ? "Reverse slightly to clear the pallet" : "Stop inside bay "+(cargo+1)+"  /  "+names[cargo]);return;
        }
        height=Mathf.MoveTowards(height,raise?TravelHeight:0,dt*.78f);
        forks.localPosition=Vector3.up*height;
        if(cargo<0)return;
        loads[cargo].localPosition=new Vector3(0,height,Reach);
        if(!lower || height>0)return;
        var pallet=loads[cargo];
        pallet.SetParent(transform.parent,true);
        pallet.SetPositionAndRotation(bays[cargo],Quaternion.identity);
        pallet.GetComponent<BoxCollider>().enabled=true;
        foreach(var mark in marks[cargo])mark.sharedMaterial=Paint("Delivered");
        done[cargo]=true;
        cargo=-1;
        Delivered++;if(Delivered==4)Achievements.Award(Badge.ForkliftExpert);CampaignSave.Changed();
        noticeUntil=0;
        Play("Unload");
        if(Delivered==4){
            engine.Stop();reverse.Stop();
            manager.CheckCompletion();
        }else manager.Sounds.Play("Correct");
    }

    void Marker(Vector3 point,string label,Color color)
    {
        Vector3 pos=view.WorldToScreenPoint(point);
        if(pos.z<=0 || pos.x<0 || pos.x>Screen.width)return;
        float x=Mathf.Clamp(pos.x,65,Screen.width-65);
        float y=Mathf.Clamp(Screen.height-pos.y,70,Screen.height-115);
        var rect=new Rect(x-61,y-13,122,26);
        GUI.color=new Color(.025f,.085f,.14f,.94f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=color;
        GUI.DrawTexture(new Rect(rect.x,rect.y+24,122,2),Texture2D.whiteTexture);
        GUI.Label(rect,label,style);
        GUI.color=Color.white;
    }

    GUIStyle style;
    void OnGUI()
    {
        if(!manager || manager.GameEnded || Time.timeScale<=0)return;
        style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        var mint=new Color(.33f,1,.74f);
        var gold=new Color(1,.81f,.3f);
        string hint;
        bool ready=false;
        if(!Driving){
            Marker(lift.position+Vector3.up*2.4f,"FORKLIFT",gold);
            bool walkOut=player.transform.position.z>16 && lift.position.z<16;
            hint=Near?"[E]  Drive forklift":walkOut?"Walk outside through the centre loading door":
                $"Go to the forklift    {Distance(player.transform.position,lift.position):0.0} m";
            if(walkOut)Marker(new Vector3(0,1,16),"EXIT",mint);
            Map(lift.position);
        }else if(cargo<0){
            int aligned=Aligned();
            ready=aligned>=0 && height<=ClearHeight;
            int next=-1;
            for(int i=0;i<4;i++){
                if(done[i])continue;
                if(next<0 || Distance(lift.position,loads[i].position)<Distance(lift.position,loads[next].position))next=i;
                Marker(loads[i].position+Vector3.up*1.32f,names[i],i==aligned?mint:gold);
            }
            hint=height>ClearHeight?"Hold F to lower forks before pickup":ready?"Aligned   /   Brake and hold R to lift "+names[aligned]:
                lift.position.z<17?"Drive straight through the centre loading door":"Line up the forks under a pallet";
            if(next>=0)Map(loads[next].position);
        }else{
            ready=CanDrop;
            Marker(bays[cargo]+Vector3.up*1.48f,$"{cargo+1:00}   {names[cargo]}",ready?mint:gold);
            hint=ready?"Brake and hold F to unload "+names[cargo]:InBay?"Reverse slightly until aligned":
                $"{names[cargo]}   /   Bay {cargo+1:00}    {Distance(Centre,bays[cargo]):0.0} m";
            Map(bays[cargo]);
        }
        if(Time.time<noticeUntil && !ready)hint=notice;
        float w=Mathf.Min(Screen.width-14,510);
        var box=new Rect((Screen.width-w)*.5f,Screen.height-80,w,66);
        GUI.color=new Color(.025f,.085f,.14f,.94f);
        GUI.DrawTexture(box,Texture2D.whiteTexture);
        GUI.color=ready?mint:gold;
        GUI.DrawTexture(new Rect(box.x,box.y,w,3),Texture2D.whiteTexture);
        style.fontSize=15;
        GUI.Label(new Rect(box.x,box.y+5,w,29),hint,style);
        GUI.color=Color.white;
        style.fontSize=12;
        GUI.Label(new Rect(box.x,box.y+33,w,25),Driving?
            "W/S  Drive     A/D  Turn     Space  Brake     R/F  Forks     E  Exit":"Deliver all four pallets to the loading zone",style);
    }

    void Map(Vector3 destination)
    {
        float unit=Mathf.Min(6,Screen.height/85f);
        var origin=new Vector2(Screen.width-12-8*unit,Screen.height-26);
        void Box(float x,float z,float w,float h,Color color){
            GUI.color=color;
            GUI.DrawTexture(new Rect(origin.x+(x-w*.5f)*unit,origin.y-(z-6+h*.5f)*unit,w*unit,h*unit),Texture2D.whiteTexture);
        }
        Box(0,21.5f,16,33,new Color(.02f,.08f,.12f,.91f));
        Color wall=new Color(.47f,.57f,.63f);
        Box(-5,16,6,.55f,wall);Box(7,16,2,.55f,wall);
        var lane=new Color(.23f,.77f,.7f,.52f);
        Box(0,22.6f,.35f,20.2f,lane);
        Box(0,12.5f,8,.35f,lane);
        for(int i=0;i<4;i++){
            Box(i%2==0?-5:5,i<2?31:22,5.6f,2.7f,wall);
            Box(bays[i].x,bays[i].z,1.9f,2,done[i]?Color.green:Color.gray);
            if(!done[i] && i!=cargo)Box(loads[i].position.x,loads[i].position.z,1.3f,1.3f,Color.white);
        }
        Box(destination.x,destination.z,1.8f,1.8f,new Color(1,.73f,.08f));
        var p=Driving?lift.position:player.transform.position;
        Box(p.x,p.z,1.5f,1.5f,Color.cyan);
        if(!Driving)return;
        p+=lift.forward*1.5f;
        Box(p.x,p.z,.72f,.72f,Color.cyan);
        GUI.color=Color.white;
    }

    void OnDestroy()
    {
        foreach(var mat in materials.Values)Destroy(mat);
    }
}

