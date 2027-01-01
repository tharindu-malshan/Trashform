using UnityEngine;

public sealed partial class BoxDelivery
{
    Transform stage,tape,roller;
    readonly Transform[] sides=new Transform[4],bottom=new Transform[4],lids=new Transform[4],items=new Transform[3];
    Camera view;
    Vector3 savedEye;
    Quaternion savedAngle;
    float savedFov;
    int step;
    bool dragging;
    static readonly Vector3[] Outward={Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
    static Vector3 Slot(int n)=>new Vector3((n-1)*.305f,.185f,0);
    // Only the growing tape strip and the background tabletop change dimensions.
    Transform Strip(string name,string color){
        var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name=name;
        part.transform.SetParent(stage,false);
        part.GetComponent<Collider>().enabled=false;
        Destroy(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().sharedMaterial=Paint(color);
        return part.transform;
    }

    void EnterBench(){
        if(!stage){
            stage=Group(null,"Packing station",Vector3.up*200);
            var top=Strip("Oak","875437");
            top.localPosition=Vector3.down*.11f;top.localScale=new Vector3(12,.15f,9);
            var mat=Model(stage,"CuttingMat",Vector3.down*.025f);
            mat.localScale=new Vector3(5/1.85f,1,3.6f);
            Model(stage,"PackingTape",new Vector3(-1.7f,0,.85f));
            var carton=Model(stage,"FoldingCarton",Vector3.zero).GetChild(0);
            for(int i=0;i<4;i++){
                int n=i+1;
                var side=sides[i]=Group(stage,"Side pivot",Outward[i]*.5f+Vector3.up*.03f);
                side.localRotation=Quaternion.LookRotation(Outward[i]);
                var lid=lids[i]=Group(side,"Lid pivot",Vector3.forward*.42f);
                var flap=bottom[i]=Group(stage,"Base pivot",side.localPosition+Vector3.up*(.012f*i));
                flap.localRotation=side.localRotation*Quaternion.Euler(-90,0,0);
                var panel=carton.Find("Side"+n);
                void Bind(Transform mesh,Transform pivot){
                    mesh.SetParent(pivot,false);
                    mesh.localPosition=Vector3.zero;
                    mesh.localRotation=Quaternion.Euler(0,180,0);
                }
                Bind(panel.Find("Topflap"+n),lid);
                Bind(panel,side);
                Bind(carton.Find("Baseflap"+n),flap);
                flap.gameObject.SetActive(false);
            }
            for(int i=0;i<3;i++){
                float offset=Finished==0?-.12f:Finished==1?-.047f:-.055f;
                items[i]=Model(stage,Stock[Finished,i],new Vector3(1.06f,.14f,(1-i)*.51f),offset);
                items[i].gameObject.SetActive(false);
            }
            tape=Strip("Tape","F9DB95");
            tape.gameObject.SetActive(false);
            roller=Model(stage,"TapeDispenser",Vector3.zero);
            roller.gameObject.SetActive(false);
            step=0;
        }
        parcel.gameObject.SetActive(false);
        stage.gameObject.SetActive(true);
        Open=true;Time.timeScale=0;
        truck.follow.enabled=false;
        view=truck.follow.GetComponent<Camera>();
        savedEye=view.transform.position;savedAngle=view.transform.rotation;savedFov=view.fieldOfView;
        view.fieldOfView=49;
        view.transform.position=stage.position+new Vector3(0,4.36f,-1.15f)*Mathf.Max(1,1.15f/view.aspect);
        view.transform.LookAt(stage.position);
        MissionAudio.Play(MissionAudio.Cue.Paper,.35f);
    }

    void LeaveBench(){
        if(step<17)Apply(0);
        dragging=false;Open=false;
        stage.gameObject.SetActive(false);
        parcel.gameObject.SetActive(true);
        if(view){view.transform.SetPositionAndRotation(savedEye,savedAngle);view.fieldOfView=savedFov;}
        if(truck && truck.follow)truck.follow.enabled=true;
        Time.timeScale=1;
    }

    // Four sides, four base flaps, seal, three products, four lids, final seal.
    bool TapeStep=>step==8 || step==16;
    bool Packing=>step>=9 && step<=11;
    Vector2 Point(Vector3 p)=>view.WorldToScreenPoint(stage.position+p);
    void Handles(out Vector2 a,out Vector2 b){
        if(TapeStep){
            float y=step==8?.09f:.49f;
            a=Point(new Vector3(-.48f,y,0));b=Point(new Vector3(.48f,y,0));
        }else if(Packing){
            a=Point(new Vector3(1.06f,.14f,(10-step)*.51f));b=Point(Slot(step-9));
        }else{
            var dir=Outward[step%4];
            a=Point(dir*(step<4?1.15f:.48f)+Vector3.up*(step<4?.03f:step<8?.42f:.85f));
            b=Point(dir*(step<4?.49f:.04f)+Vector3.up*(step<4?.87f:step<8?.065f:.47f));
        }
    }
    void Apply(float t){
        if(TapeStep){
            roller.gameObject.SetActive(t>0 && t<1);
            roller.localPosition=new Vector3(t-.5f,step==8?.09f:.5f,0);
            tape.gameObject.SetActive(t>0);
            tape.localPosition=new Vector3(-.49f+.49f*t,step==8?.081f:.48f,0);
            tape.localScale=new Vector3(.98f*t,.012f,.115f);
        }else if(Packing){
            int i=step-9;
            items[i].localPosition=Vector3.Lerp(new Vector3(1.06f,.14f,(1-i)*.51f),Slot(i),t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*.64f);
        }else{
            int i=step%4;
            if(step<4)sides[i].localRotation=Quaternion.LookRotation(Outward[i])*Quaternion.Euler(-90*t,0,0);
            else if(step<8)bottom[i].localRotation=Quaternion.LookRotation(Outward[i])*Quaternion.Euler(-90-90*t,0,0);
            else{
                lids[i].localPosition=Vector3.forward*(.42f+t*(i<2?0:.019f));
                lids[i].localRotation=Quaternion.Euler(-90*t,0,0);
            }
        }
    }
    void Drag(Vector2 mouse,bool down,bool up){
        Handles(out var a,out var b);
        if(down && Vector2.Distance(a,mouse)<32)dragging=true;
        if(!dragging)return;
        var delta=b-a;
        float t=Mathf.Clamp01(Vector2.Dot(mouse-a,delta)/delta.sqrMagnitude);
        Apply(t);
        if(!up)return;
        dragging=false;
        if(Vector2.Distance(mouse,b)>35 || t<.6f){Apply(0);return;}
        Apply(1);
        MissionAudio.Play(TapeStep?MissionAudio.Cue.Fasten:Packing?MissionAudio.Cue.Swap:MissionAudio.Cue.Paper,.29f);
        AdvanceFold();
        CampaignSave.Changed();
    }
    void AdvanceFold(){
        step++;
        if(step==4)foreach(var f in bottom)f.gameObject.SetActive(true);
        if(step==9){
            foreach(var item in items)item.gameObject.SetActive(true);
            tape=Strip("Top tape","FADB94");
            tape.gameObject.SetActive(false);
        }
        if(step!=17)return;
        LeaveBench();
        Destroy(stage.gameObject);stage=null;
        Destroy(parcel.gameObject);
        parcel=Model(null,"DeliveryBox",Vector3.zero,-.225f);
        state=State.Deliver;
    }

    void BenchHud(){
        GUI.depth=-100;
        string task=step<4?"Raise sides":step<8?"Fold base":TapeStep?"Tape the seam":Packing?"Pack "+goods[Finished]:"Close lid";
        Banner(shops[Finished]+"   /   "+task+"     "+(step+1)+" of 17",12,390);
        Banner("Drag mint to gold     /     ESC   Leave bench",Screen.height-52,394);
        Handles(out var a,out var b);
        a.y=Screen.height-a.y;b.y=Screen.height-b.y;
        void Dot(Vector2 p,float r,Color c)=>GUI.DrawTexture(new Rect(p.x-r,p.y-r,r*2,r*2),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,r);
        for(int i=1;i<9;i++)Dot(Vector2.Lerp(a,b,i*.1f),2,Color.white);
        Dot(b,13,new Color(1,.76f,.2f));Dot(b,7,Color.black);
        Dot(a,14,Mint);Dot(a,6,Color.black);
        if(dragging)Dot(Event.current.mousePosition,8,Mint);
    }
}

