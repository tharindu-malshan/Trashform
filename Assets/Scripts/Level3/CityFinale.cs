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
    int items,trees;
    bool credits,leaving;
    const float Tour=15;
    static readonly Color Mint=new Color32(87,239,186,255),Ink=new Color32(6,27,43,247),Pale=new Color32(185,216,228,255);
    public void Begin(RebuildTruck truck,int grown){
        trees=grown;
        var cargo=truck.GetComponent<CargoMission>();
        items=cargo.DeliveredUnits;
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
        clock+=Time.unscaledDeltaTime;
        if(clock<Tour && (Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape)))clock=Tour;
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
    void OnDisable(){if(cam)Time.timeScale=1;}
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
        if(!cam||leaving)return;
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
        float scale=Mathf.Min(w/900,h/640);
        GUI.matrix=Matrix4x4.TRS(new Vector3(w*.06f,(h-534*scale)*.5f),Quaternion.identity,Vector3.one*scale);
        Fill(new Rect(0,0,462,534),Ink);Fill(new Rect(36,34,49,4),Mint);
        Text(new Rect(98,19,330,34),"TRASHFORM   /   "+(credits?"CREDITS":"GAME COMPLETE"),15,Mint);
        Text(new Rect(34,62,420,68),credits?"The team":"City restored",46,Color.white);
        if(credits){
            Text(new Rect(36,145,395,238),"Design, art and development\nTRASHFORM team\n\nBuilt with Unity and Blender\n\nRestoration sound effects\nBigSoundBank  /  Joseph Sardin  /  CC0",18,Pale);
            if(Button(new Rect(36,431,390,58),"Back",true))credits=false;
        }else{
            Text(new Rect(36,127,405,36),"Congratulations! All five missions complete.",17,Pale);
            string[] labels={"Materials recycled","Packages delivered","Missions complete","Trees grown"};
            int missions=(GetComponent<ParkRestoration>().Completed==5?1:0)
                +(GetComponent<BoxDelivery>().Finished==3?1:0)
                +(GetComponent<StationRepair>().Complete?1:0)
                +(GetComponent<WindowRepair>().Complete?1:0)
                +(GetComponent<ParkGarden>().Complete?1:0);
            int[] scores={items,GetComponent<CargoMission>().Deliveries,missions,trees};
            for(int i=0;i<4;i++){
                float y=183+47*i;
                Fill(new Rect(36,y,390,1),new Color(.22f,.37f,.44f));
                Text(new Rect(36,y,283,46),labels[i],18,Color.white);
                Text(new Rect(280,y,146,46),scores[i].ToString("00"),23,Mint,TextAnchor.MiddleRight);
            }
            if(Button(new Rect(36,385,390,58),"Play Again",true))ReturnToCity(false);
            if(Button(new Rect(36,456,190,48),"Main Menu"))ReturnToCity(true);
            if(Button(new Rect(236,456,190,48),"Credits"))credits=true;
        }
        GUI.matrix=old;
    }
}
