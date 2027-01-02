using UnityEngine;

public sealed class CityFinale : MonoBehaviour
{
    Camera cam;
    RestoredStreet street;
    Vector3 start;
    Quaternion rotation;
    Light sun;
    Color oldSky;
    float clock,fog,lightLevel;
    int items,trees,missions,shops,packages;
    CampaignSave.Summary results;
    Texture2D star;
    bool celebrated,endingStarted;
    static readonly Color Gold=new Color32(255,210,93,255),Panel=new Color32(17,51,70,255);
    bool credits,leaving;
    const float Tour=15;
    static readonly Color Mint=new Color32(87,239,186,255),Ink=new Color32(6,27,43,247),Pale=new Color32(185,216,228,255);
    public void Begin(RebuildTruck truck,int grown){
        Achievements.Award(Badge.GreenArchitect);
        CampaignSave.Restored();
        if(CampaignSave.Completed)Achievements.Award(Badge.PlanetHero);
        trees=grown;
        var cargo=truck.GetComponent<CargoMission>();
        items=cargo.DeliveredUnits;
        packages=cargo.Deliveries;
        shops=GetComponent<BoxDelivery>().Finished;
        missions=(GetComponent<ParkRestoration>().Completed==5?1:0)
            +(shops==3?1:0)+(GetComponent<StationRepair>().Complete?1:0)
            +(GetComponent<WindowRepair>().Complete?1:0)+(GetComponent<ParkGarden>().Complete?1:0);
        results=CampaignSave.Results;
        star=EcoHUD.ShapeTexture(1);
        truck.enabled=false;
        truck.follow.enabled=false;
        cam=truck.follow.GetComponent<Camera>();
        start=cam.transform.position;rotation=cam.transform.rotation;
        fog=RenderSettings.fogDensity;
        oldSky=cam.backgroundColor;
        sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
        if(sun)lightLevel=sun.intensity;
        Time.timeScale=0;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }

    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    void Update(){
        if(!cam || leaving)return;
        if(endingStarted && !celebrated)return;
        clock+=Time.unscaledDeltaTime;
        if(clock<Tour && (Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape)))clock=Tour;
        if(clock>=Tour && !endingStarted){
            endingStarted=true;
            clock=Tour;
            Achievements.ClearNotifications();
            OpeningCinematic.StartEnding(ShowSummary);
        }
        AnimateCity();
    }
    void ShowSummary(){
        if(!this || leaving)return;
        clock=Tour;
        celebrated=true;
        var sound=gameObject.AddComponent<AudioSource>();
        sound.PlayOneShot(Resources.Load<AudioClip>("Recycling/Victory"),.38f);
    }
    void AnimateCity(){
        float clean=Ease(0,4,clock);
        RenderSettings.fogDensity=fog*(1-clean);
        if(clean>=1)RenderSettings.fog=false;
        if(sun)sun.intensity=lightLevel*(1+.18f*clean);
        if(clock>=2.5f && !street){
            cam.clearFlags=CameraClearFlags.SolidColor;
            GetComponent<CargoMission>().ClearWorksites();
            street=new GameObject("City life").AddComponent<RestoredStreet>();
            street.Reveal();
        }
        if(street){
            cam.backgroundColor=Color.Lerp(oldSky,new Color(.32f,.72f,.98f),clean);
            street.Animate(clock-2.5f);
            MissionAudio.Garden(1);
        }
        if(clock<6){
            float t=Ease(0,2.55f,clock);
            var eye=new Vector3(-21+clock*1.5f,12+clock*.56f,-3);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(start,eye,t),Quaternion.Slerp(rotation,Quaternion.LookRotation(new Vector3(-16,1,16)-eye),t));
        }else if(clock<10.5f){
            float t=clock-6;
            View(new Vector3(-26+t*3.6f,3.3f+t*.52f,-.3f),new Vector3(9,4,3));
        }else{
            float angle=(clock-10.5f)*.12f;
            var centre=new Vector3(-8,1,8);
            var eye=centre+new Vector3(Mathf.Sin(angle)*31,Mathf.Lerp(30,19,EasyEnd()),-Mathf.Cos(angle)*31);
            View(eye,centre+new Vector3(0,3,0));
        }
    }
    float EasyEnd()=>Ease(10.5f,Tour,clock);
    void View(Vector3 eye,Vector3 target)=>cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));

    public void ReturnToCity(bool menu){
        if(leaving)return;
        leaving=true;
        PauseMenu.ReturnToStart(menu);
    }
    void OnDestroy(){if(star)Destroy(star);}
    void OnDisable(){if(cam && !LevelLoading.Busy)Time.timeScale=1;}
    static void Fill(Rect rect,Color c){
        Color before=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=before;
    }
    static void Text(Rect r,string s,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft){
        GUI.Label(r,s,new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=size,alignment=align,normal={textColor=color}});
    }
    static bool Button(Rect r,string s,bool primary=false){
        var hover=r.Contains(Event.current.mousePosition);
        Fill(r,primary?(hover?Color.white:Mint):(hover?new Color(.16f,.35f,.42f):new Color(.09f,.21f,.29f)));
        Text(r,s,19,primary?Ink:Color.white,TextAnchor.MiddleCenter);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void OnGUI(){
        if(!cam||leaving || (endingStarted && !celebrated))return;
        GUI.depth=-300;
        float w=Screen.width,h=Screen.height;
        if(clock<Tour){
            Fill(new Rect(0,0,w,h*.066f),Ink);Fill(new Rect(0,h*.934f,w,h*.066f),Ink);
            Text(new Rect(22,h*.934f,w-44,h*.066f),clock<2.5f?"FIVE TREES PLANTED":clock<6?"COMMUNITY PARK":clock<10.5f?"BACK ON THE STREETS":"A CITY RESTORED",14,Mint);
            Text(new Rect(0,h*.934f,w-22,h*.066f),"SPACE    Skip",14,Pale,TextAnchor.MiddleRight);
            RebuildHud.Win(5,clock,2.05f);
        foreach(float cut in new[]{2.5f,6f,10.5f}){
                float a=1-Ease(.06f,.55f,Mathf.Abs(clock-cut));
                if(a>0)Fill(new Rect(0,0,w,h),cut==2.5f?new Color(1,.98f,.83f,a):new Color(.01f,.04f,.07f,a));
            }
            return;
        }
        var old=GUI.matrix;
        float scale=Mathf.Min(w/1180,h/738);
        GUI.matrix=Matrix4x4.TRS(new Vector3((w-1090*scale)/2,(h-660*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        GUI.DrawTexture(new Rect(0,0,1090,660),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Ink,0,24);
        if(credits){
            Text(new Rect(48,36,880,70),"The team",42,Color.white);
            Text(new Rect(48,122,950,390),"Design, art and development\n" + CityMenu.TeamNames + "\n\nBuilt with Unity and Blender\n\nRestoration sound effects\nBigSoundBank  /  Joseph Sardin  /  CC0",22,Pale);
            if(Button(new Rect(48,558,220,56),"Back",true))credits=false;
        }else DrawSummary();
        GUI.matrix=old;
    }

    void DrawSummary(){
        float t=clock-Tour;
        float count=Ease(.1f,1.35f,t);
        var r=results;
        var right=TextAnchor.MiddleRight;
        var center=TextAnchor.MiddleCenter;
        Achievements.Medal(40,44-14*Mathf.Sin(Ease(0,.8f,t)*Mathf.PI),true);
        Text(new Rect(112,22,620,30),CampaignSave.IsReplay?"TRASHFORM    /    LEVEL 03 REPLAY":"TRASHFORM    /    FINAL GAME SUMMARY",17,Mint);
        Text(new Rect(110,47,660,62),"City restored!",44,Color.white);
        int rebuild=missions==5?3:0;
        int total=3+r.FactoryStars+rebuild;
        Text(new Rect(745,25,304,30),"TOTAL STARS",17,Pale,right);
        Text(new Rect(745,51,304,52),r.city && r.factory && rebuild>0?Mathf.RoundToInt(total*count)+" / 9":"-- / 9",38,Gold,right);
        void Card(int col,string name,int stars){
            int x=38+col*342;
            GUI.DrawTexture(new Rect(x,130,330,292),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Panel,0,15);
            Text(new Rect(x+18,142,294,36),name,22,Color.white,center);
            if(stars==0)Text(new Rect(x,184,330,44),"No recorded rating",17,Pale,center);
            else for(int j=0;j<3;j++){
                float pop=Ease(0,.24f,t-.11f*(col*3+j));
                float size=42*(pop+.19f*Mathf.Sin(pop*Mathf.PI));
                var tint=GUI.color;
                GUI.color=j<stars?Gold:new Color(.23f,.36f,.43f);
                if(size>0)GUI.DrawTexture(new Rect(x+165+(j-1)*53-size/2,206-size/2,size,size),star);
                GUI.color=tint;
            }
        }
        void Row(int col,int row,string label,int value,int max,bool known=true){
            int x=58+col*342,y=239+row*43;
            Fill(new Rect(x,y,290,1),new Color(.15f,.29f,.36f));
            Text(new Rect(x,y,204,42),label,17,Pale);
            string number=known?Mathf.RoundToInt(value*count)+(max>0?" / "+max:""):"--";
            Text(new Rect(x+190,y,100,42),number,19,Mint,right);
        }
        Card(0,"01   Clean city",r.city?3:0);
        Row(0,0,"Waste collected",r.collected,25,r.city);
        Row(0,1,"Drains cleared",r.drains,3,r.city);
        Row(0,2,"Dogs rescued",r.dogs,2,r.city);
        Row(0,3,"Streets washed",r.streets,3,r.city);
        Card(1,"02   Recycling",r.FactoryStars);
        Row(1,0,"Waste recycled",r.recycled,25,r.factory);
        Row(1,1,"Sorting mistakes",r.mistakes,0,r.factory);
        Row(1,2,"Machines activated",r.machines,4,r.factory);
        Row(1,3,"Pallets delivered",r.pallets,4,r.factory);
        Card(2,"03   City rebuild",rebuild);
        Row(2,0,"Packages delivered",packages,4);
        Row(2,1,"Shops restored",shops,3);
        Row(2,2,"Trees planted",trees,5);
        Row(2,3,"Missions complete",missions,5);
        int seconds=Mathf.FloorToInt(r.seconds);
        string duration=seconds>=3600?$"{seconds/3600}:{seconds/60%60:00}:{seconds%60:00}":$"{seconds/60:00}:{seconds%60:00}";
        void Metric(int col,string label,string value){
            int x=38+col*342;
            Text(new Rect(x,439,330,30),label,15,Pale,center);
            Text(new Rect(x,467,330,44),value,26,Color.white,center);
        }
        Metric(0,"CAMPAIGN PLAY TIME",r.timed?duration:"--");
        Metric(1,"ACHIEVEMENTS",Achievements.Count+" / 11");
        Metric(2,"PLAYER TITLE",Achievements.Title);
        Text(new Rect(36,519,1018,34),r.city && r.factory?"City restoration complete   /   "+items+" material units delivered":"Earlier results were not recorded for this save.",17,Mint,center);
        if(Button(new Rect(38,574,330,56),CampaignSave.IsReplay?"Replay Level":"Play Again",true)){
            if(CampaignSave.IsReplay){Time.timeScale=1;CampaignSave.Resume(3);}
            else ReturnToCity(false);
        }
        if(Button(new Rect(380,574,330,56),"Credits"))credits=true;
        if(Button(new Rect(722,574,330,56),"Main Menu"))ReturnToCity(true);
        if(t<3)for(int i=0;i<56;i++){
            float y=-100-(i%9)*39+t*(315+i%7*21);
            if(y<0 || y>655)continue;
            float x=20+i*137%1040+16*Mathf.Sin(t*4+i);
            Fill(new Rect(x,y,6,10),i%2==0?Gold:Mint);
        }
    }
}
