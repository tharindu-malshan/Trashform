using System.Collections.Generic;
using UnityEngine;

public sealed partial class MachineRepair : MonoBehaviour
{
    enum Step { Waiting, Toolbox, Return, Loosen, Lift, Remove, Install, Oil, CloseCover, Tighten, Ready }
    Step step;
    FactoryEntrance gate;
    RecyclingStation machine;
    RecyclingAudio sounds;
    Transform toolbox, board, cover, broken, spare, wrench, oil, warning;
    readonly Transform[] bolts = new Transform[4];
    readonly bool[] turned = new bool[4];
    readonly Dictionary<string,Material> finishes = new();
    Camera view;
    Light beacon;
    AudioSource alarm, tools;
    Vector3 eye;
    Quaternion aim;
    CursorLockMode oldLock;
    bool oldCursor, following;
    float speed, fov, nextAlarm, hold, zoom;
    int boltIndex = -1, count;
    public bool Open { get; private set; }
    internal void ClearAisle() => toolbox.gameObject.SetActive(false);
    bool Fault => step != Step.Waiting && step != Step.Ready;
    bool AtTools => Vector3.ProjectOnPlane(gate.player.position-toolbox.position,Vector3.up).magnitude < 2.2f;
    internal bool Faulted(RecyclingStation station) => station==machine && Fault;
    internal string Status(RecyclingStation station) => Faulted(station) ? "Fault" : station.Progress;

    internal void Setup(FactoryEntrance entrance, RecyclingStation chosen, RecyclingAudio bus)
    {
        gate=entrance;
        machine=chosen;
        sounds=bus;
        view=Camera.main;
        tools=gameObject.AddComponent<AudioSource>();
        toolbox=Model("Toolbox",transform,1.15f);
        toolbox.position=transform.position+new Vector3(-5.05f,.91f,8f);
        var bench=Cube("Service bench",toolbox,new Vector3(0,-.64f,0),new Vector3(1.55f,.54f,.84f),"Iron");
        bench.GetComponent<Collider>().enabled=true;
        Cube("Worktop",toolbox,new Vector3(0,-.35f,0),new Vector3(1.65f,.09f,.94f),"Gold");
    }

    Material Finish(string id)
    {
        if(finishes.TryGetValue(id,out var mat))return mat;
        Color color=id switch {
            "Smoke"=>new Color(.31f,.33f,.34f), "Gold"=>new Color(1,.62f,.08f), "Red"=>new Color(.85f,.17f,.09f),
            "Rust"=>new Color(.68f,.28f,.11f), "Steel"=>new Color(.58f,.71f,.78f),
            "Mint"=>new Color(.12f,.92f,.71f), _=>new Color(.09f,.16f,.22f)
        };
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")){color=color};
        mat.SetFloat("_Metallic",id=="Steel"?.54f:.16f);
        mat.SetFloat("_Smoothness",.4f);
        finishes.Add(id,mat);
        return mat;
    }

    Transform Cube(string id,Transform parent,Vector3 pos,Vector3 size,string color)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=id;
        obj.GetComponent<Collider>().enabled=false;
        obj.GetComponent<Renderer>().sharedMaterial=Finish(color);
        obj.transform.position=parent.position+pos;
        obj.transform.localScale=size;
        obj.transform.SetParent(parent,true);
        return obj.transform;
    }

    Transform Model(string id,Transform parent,float width)
    {
        var pivot=new GameObject(id).transform;
        pivot.position=parent.position;
        var model=Instantiate(Resources.Load<GameObject>("MachineRepair/"+id),pivot);
        var parts=model.GetComponentsInChildren<Renderer>();
        var bounds=parts[0].bounds;
        foreach(var part in parts){
            bounds.Encapsulate(part.bounds);
            part.sharedMaterial=Finish(part.name.Split('.')[0]);
        }
        float ratio=width/bounds.size.x;
        model.transform.localPosition=(pivot.position-bounds.center)*ratio;
        model.transform.localScale*=ratio;
        model.transform.RotateAround(pivot.position,Vector3.up,180);
        pivot.SetParent(parent,true);
        return pivot;
    }

    void Sound(string id)
    {
        var clip=Resources.Load<AudioClip>("Level3/"+id);
        if(clip)tools.PlayOneShot(clip,.32f);
    }

    void Effect(bool spark)
    {
        var obj=new GameObject(spark?"Sparks":"Smoke");
        obj.transform.SetParent(warning,false);
        obj.transform.localRotation=Quaternion.Euler(-90,0,0);
        var fx=obj.AddComponent<ParticleSystem>();
        fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=fx.main;
        main.startLifetime=spark?.42f:1.45f;
        main.startSpeed=spark?3f:.94f;
        main.startSize=spark?.036f:.24f;
        main.gravityModifier=spark?.66f:0;
        main.startColor=spark?new Color(1,.62f,.05f):new Color(.18f,.21f,.23f,.56f);
        var shape=fx.shape;
        shape.radius=.11f;
        shape.angle=spark?45:16;
        var emission=fx.emission;
        emission.rateOverTime=spark?21:7;
        var renderer=fx.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=Finish(spark?"Gold":"Smoke");
        if(spark){
            renderer.renderMode=ParticleSystemRenderMode.Stretch;
            renderer.velocityScale=.045f;
        }else{
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var size=fx.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,.2f),new Keyframe(.48f,1.12f),new Keyframe(1,0)));
        }
        fx.Play();
    }

    void BreakDown()
    {
        step=Step.Toolbox;CampaignSave.Changed();
        warning=new GameObject(machine.MaterialName+" drive fault").transform;
        warning.position=machine.Panel+Vector3.up*.49f;
        warning.SetParent(transform,true);
        beacon=warning.gameObject.AddComponent<Light>();
        beacon.color=Color.red;
        beacon.range=3;
        alarm=warning.gameObject.AddComponent<AudioSource>();
        alarm.playOnAwake=false;
        alarm.clip=Resources.Load<AudioClip>("Recycling/JamAlarm");
        alarm.volume=.15f;
        alarm.pitch=.78f;
        Effect(false);
        Effect(true);
        sounds.Play("Wrong");
    }

    internal bool Interact()
    {
        if(step==Step.Toolbox && AtTools){
            step=Step.Return;CampaignSave.Changed();
            toolbox.GetChild(0).gameObject.SetActive(false);
            Sound("Pickup");
            return true;
        }
        if(!machine.InReach(gate.player.position) || step==Step.Ready)return false;
        if(step==Step.Waiting)BreakDown();
        else if(step!=Step.Toolbox)Enter();
        return true;
    }

    internal string Hint(string normal)
    {
        if(!Fault){
            if(step==Step.Ready && !machine.Running && !machine.Done && machine.InReach(gate.player.position))
                return "[E]  Restart "+machine.MaterialName+" machine";
            return normal;
        }
        bool fetch=step==Step.Toolbox;
        Vector3 pos=fetch?toolbox.position:machine.Panel;
        var pixel=view.WorldToScreenPoint(pos+Vector3.up*1.05f);
        if(pixel.z>0){
            float x=Mathf.Clamp(pixel.x-76,5,Screen.width-157);
            float hudScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float top=x<300*hudScale ? 250*hudScale : 110*hudScale;
            GUI.Box(new Rect(x,Mathf.Clamp(Screen.height-pixel.y,top,Screen.height-108),152,28),fetch?"TOOLBOX":"REPAIR REQUIRED");
        }
        if(fetch && AtTools)return "[E]  Take toolbox";
        if(!fetch && machine.InReach(gate.player.position))return "[E]  Repair "+machine.MaterialName+" drive";
        if(normal.StartsWith("[E]")&&!machine.InReach(gate.player.position))return normal;
        var d=pos-gate.player.position;
        string dir=(Mathf.Abs(d.z)>1?(d.z>0?"N":"S"):"")+(Mathf.Abs(d.x)>1?(d.x>0?"E":"W"):"");
        return machine.MaterialName+" fault   /   "+(fetch?"Toolbox":"Repair")+"   "+dir+"  "+d.magnitude.ToString("0")+" m";
    }

    void BuildView()
    {
        // Isolate the close-up from the four differently oriented machine meshes.
        board=new GameObject("Gearbox inspection").transform;
        board.position=machine.Panel+Vector3.up*80;
        board.SetParent(transform,true);
        Cube("Housing",board,new Vector3(0,0,.45f),new Vector3(18,10,.4f),"Iron");
        Cube("Gear bed",board,new Vector3(0,0,.2f),new Vector3(3.45f,2.3f,.1f),"Steel");
        Cube("Recess",board,new Vector3(0,0,.12f),new Vector3(3.27f,2.13f,.1f),"Iron");
        for(int i=-1;i<=1;i+=2){
            Cube("Rail",board,new Vector3(i*1.85f,0,.1f),new Vector3(.13f,6,.15f),"Gold");
            Cube("Trim",board,new Vector3(i*2.1f,0,.1f),new Vector3(.18f,6,.15f),"Steel");
        }
        cover=Model("RepairPanel",board,3.1f);
        cover.localPosition=Vector3.back*.27f;
        broken=Model("BrokenGear",board,1.55f);
        spare=Model("ReplacementGear",board,1.55f);
        spare.gameObject.SetActive(false);
        Cube("Axle",board,Vector3.zero,new Vector3(.13f,.13f,.21f),"Gold");
        for(int i=0;i<4;i++){
            bolts[i]=Model("Bolt",board,.22f);
            bolts[i].localPosition=new Vector3(i%2==0?-1.24f:1.24f,i<2?.78f:-.78f,-.52f);
        }
        wrench=Model("Spanner",board,.85f);
        oil=Model("OilCan",board,.64f);
        var lamp=new GameObject("Service lamp").AddComponent<Light>();
        lamp.transform.SetParent(board,false);
        lamp.transform.localPosition=new Vector3(-.65f,1,-3);
        lamp.range=8;
        lamp.intensity=4;
    }

    void Enter()
    {
        if(!board)BuildView();
        if(step==Step.Return)step=Step.Loosen;
        Open=true;
        speed=Time.timeScale;
        Time.timeScale=0;
        oldLock=Cursor.lockState;
        oldCursor=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        following=gate.follow.enabled;
        gate.follow.enabled=false;
        eye=view.transform.position;
        aim=view.transform.rotation;
        fov=view.fieldOfView;
        view.transform.SetPositionAndRotation(board.position+Vector3.back*4,Quaternion.identity);
        zoom=0;
        warning.gameObject.SetActive(false);
        board.gameObject.SetActive(true);
        Refresh();
    }

    void Leave()
    {
        if(!Open)return;
        Open=false;
        hold=0;
        boltIndex=-1;
        board.gameObject.SetActive(false);
        if(view)view.transform.SetPositionAndRotation(eye,aim);
        if(view)view.fieldOfView=fov;
        if(gate && gate.follow)gate.follow.enabled=following;
        Time.timeScale=speed;
        Cursor.lockState=oldLock;
        Cursor.visible=oldCursor;
        warning.gameObject.SetActive(Fault);
    }

    void OnDisable()=>Leave();
    void OnDestroy(){
        foreach(var mat in finishes.Values)Destroy(mat);
    }

    bool Bolting => step==Step.Loosen || step==Step.Tighten;
    void Refresh()
    {
        cover.gameObject.SetActive(Bolting || step==Step.Lift);
        broken.gameObject.SetActive(step==Step.Remove || step==Step.Loosen || step==Step.Lift);
        spare.gameObject.SetActive(step==Step.Oil || step==Step.CloseCover || step==Step.Tighten);
        wrench.gameObject.SetActive(Bolting);
        oil.gameObject.SetActive(step==Step.Oil);
        for(int i=0;i<4;i++)bolts[i].gameObject.SetActive(Bolting && (step==Step.Tighten || !turned[i]));
    }

    void Update()
    {
        if(!Fault)return;
        if(!Open){
            if(Time.timeScale<=0)return;
            beacon.intensity=Mathf.Repeat(Time.time,.72f)<.36f?7:.4f;
            if(Time.time>=nextAlarm){alarm.Play();nextAlarm=Time.time+4;}
            return;
        }
        zoom=Mathf.MoveTowards(zoom,1,Time.unscaledDeltaTime*3);
        view.fieldOfView=Mathf.Max(49,Mathf.Atan(2.06f/(3.4f*view.aspect))*Mathf.Rad2Deg*2)+10*(1-zoom);
        Vector3 mouse=view.ScreenToWorldPoint(new Vector3(Input.mousePosition.x,Input.mousePosition.y,3.48f))-board.position;
        if(Input.GetKeyDown(KeyCode.Escape)){Leave();return;}
        Work(mouse,Input.GetMouseButton(0),Input.GetMouseButtonDown(0),Time.unscaledDeltaTime);
    }

    void Work(Vector2 mouse,bool held,bool click,float dt)
    {
        if(!Open)return;
        if(Bolting){
            int hit=-1;
            for(int i=0;i<4;i++)
                if(!turned[i] && Vector2.Distance(mouse,bolts[i].localPosition)<.25f)hit=i;
            if(hit!=boltIndex || !held)hold=0;
            boltIndex=hit;
            if(hit>=0 && held){
                if(hold==0)Sound("Fasten");
                hold=Mathf.Min(1,hold+dt/.58f);
                bolts[hit].localRotation=Quaternion.Euler(0,0,(step==Step.Loosen?1:-1)*hold*360);
            }
            wrench.localRotation=Quaternion.Euler(0,0,-30+Mathf.Sin(hold*12)*24);
            wrench.localPosition=new Vector3(mouse.x,mouse.y,-.72f)*.94f+wrench.localRotation*Vector3.right*.31f;
            if(hold<1)return;
            turned[hit]=true;
            count++;
            hold=0;
            if(step==Step.Tighten)bolts[hit].localPosition+=Vector3.forward*.07f;
            if(count==4){
                if(step==Step.Tighten){
                    step=Step.Ready;CampaignSave.Changed();
                    machine.Repaired();
                    sounds.Play("Correct");
                    Leave();
                    return;
                }
                step=Step.Lift;
                count=0;
                System.Array.Clear(turned,0,4);
            }
        }
        else if(step==Step.Oil){
            oil.localPosition=new Vector3(mouse.x+.35f,mouse.y+.16f,-.56f);
            oil.localRotation=Quaternion.Euler(0,0,held?65:0);
            if(!held || mouse.magnitude>.73f)return;
            if(hold==0)Sound("Water");
            hold=Mathf.Min(1,hold+dt/1.25f);
            spare.localRotation=Quaternion.Euler(0,0,hold*90);
            if(hold<1)return;
            hold=0;
            step=Step.CloseCover;
        }
        else{
            if(!click || mouse.magnitude>.82f)return;
            Sound("Latch");
            switch(step){
                case Step.Lift:step=Step.Remove;break;
                case Step.Remove:step=Step.Install;break;
                case Step.Install:step=Step.Oil;break;
                case Step.CloseCover:step=Step.Tighten;break;
            }
        }
        Refresh();CampaignSave.Changed();
    }

    void OnGUI()
    {
        if(!Open)return;
        string text=step switch{
            Step.Loosen=>"Hold each bolt to loosen it",
            Step.Lift=>"Click the cover to lift it off",
            Step.Remove=>"Click the damaged gear to remove it",
            Step.Install=>"Click the axle to fit the replacement gear",
            Step.Oil=>"Hold on the new gear to apply oil",
            Step.CloseCover=>"Click the centre to replace the cover",
            _=>"Hold each bolt to tighten it"
        };
        float w=Mathf.Min(490,Screen.width-10);
        var style=new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        var saved=GUI.color;
        GUI.Box(new Rect((Screen.width-w)/2,12,w,40),machine.MaterialName.ToUpper()+"   /   DRIVE REPAIR     •     "+((int)step-2)+" / 7",style);
        GUI.Box(new Rect((Screen.width-w)/2,Screen.height-66,w,52),text+(Bolting?"    "+count+"/4":"")+"     |     Esc",style);
        GUI.color=new Color(.34f,1,.78f);
        if(hold>0)GUI.DrawTexture(new Rect((Screen.width-w)/2,Screen.height-19,w*hold,5),Texture2D.whiteTexture);
        if(Bolting){
            for(int i=0;i<4;i++){
                if(turned[i])continue;
                Vector3 pt=view.WorldToScreenPoint(bolts[i].position);
                GUI.Label(new Rect(pt.x-22,Screen.height-pt.y-43,44,22),"▼",style);
            }
        }
        GUI.color=saved;
    }
}

