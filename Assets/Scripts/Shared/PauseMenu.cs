using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public sealed class PauseMenu : MonoBehaviour
{
    const string First = "Level1_PollutedCity";
    static readonly Color Ink = new Color32(6,27,43,255), Mint = new Color32(87,239,186,255),
        Pale = new Color32(189,218,230,255), Slate = new Color32(20,51,69,255);
    static readonly string[] Choices = {"Resume","Save Game","Restart Level","Main Menu","How to Play","Achievements"};
    string level;
    bool paused, previousAudio, previousCursor;
    CursorLockMode previousLock;
    float speed, opened;
    GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register(){
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void Attach(Scene scene, LoadSceneMode mode){
        if(mode != LoadSceneMode.Single || FindAnyObjectByType<PauseMenu>())return;
        string title = scene.name switch {
            First => "01    /    Polluted City",
            "Level2_Recycle" => "02    /    Recycling Centre",
            "Level3_Rebuild" => "03    /    City Rebuild",
            _ => null
        };
        if(title != null)new GameObject("TRASHFORM Pause").AddComponent<PauseMenu>().level = title;
    }

    bool awards;
    void OpenAwards()=>awards=true;
    PlayGuide guide;
    void OpenGuide(){
        guide=new PlayGuide(SceneManager.GetActiveScene().name switch {
            First=>1,"Level2_Recycle"=>2,_=>3
        });
    }
    void Update(){
        if(LevelLoading.Busy)return;
        // Repair and cleaning interactions use unscaled time while physics is stopped.
        if(!paused && !OpeningCinematic.Playing && Application.isFocused)
            CampaignSave.Tick(Time.unscaledDeltaTime);
        if(awards){if(Input.GetKeyDown(KeyCode.Escape))awards=false;return;}
        if(guide!=null){if(guide.HandleInput())guide=null;return;}
        if(Input.GetKeyDown(KeyCode.Escape))Toggle();
    }

    public void Toggle(){
        if(paused){Resume();return;}
        // Cinematics, repair views and results already own the pause state.
        if(Time.timeScale <= 0 || FindAnyObjectByType<CityMenu>() || FindAnyObjectByType<OpeningCinematic>())return;
        previousAudio = AudioListener.pause;
        previousCursor = Cursor.visible;
        previousLock = Cursor.lockState;
        speed = Time.timeScale;
        CityAudio.Live?.Click();
        paused = true;
        opened = Time.unscaledTime;
        Time.timeScale = 0;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void LateUpdate()=>CampaignSave.Flush();
    public void SaveGame(){if(paused)CampaignSave.Manual();}

    void OnDisable()=>Resume();

    public void Resume(){
        if(!paused)return;
        CityAudio.Live?.Click();
        awards=false;
        guide=null;
        paused = false;
        Time.timeScale = speed;
        AudioListener.pause = previousAudio;
        Cursor.lockState = previousLock;
        Cursor.visible = previousCursor;
    }

    public void Restart(){
        if(!paused)return;
        Resume();
        string scene = SceneManager.GetActiveScene().name;
        CampaignSave.Restart();
        if(scene == First)ClearRun();
        LevelLoading.Load(scene);
    }

    static void ClearRun(){
        CargoMission.ResetProgress();
        if(WasteInventoryManager.Instance)WasteInventoryManager.Instance.ClearInventory();
    }

    public void MainMenu(){
        if(!paused)return;
        Resume();
        ReturnToStart(true);
    }

    public static void ReturnToStart(bool menu){
        Time.timeScale = 1;
        CampaignSave.Flush();
        ClearRun();
        void Loaded(Scene scene, LoadSceneMode mode){
            SceneManager.sceneLoaded -= Loaded;
            if(menu || CampaignSave.IsReplay)CityMenu.Boot();
            else {
                CampaignSave.NewGame();
                OpeningCinematic.StartOpening();
            }
        }
        SceneManager.sceneLoaded += Loaded;
        SceneManager.LoadScene(First);
    }

    static void Box(Rect r,Color color,float radius=0){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    void Text(Rect r,string value,int size,Color color){
        style ??= new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        style.normal.textColor=color;
        style.fontSize=size;
        GUI.Label(r,value,style);
    }

    void OnGUI(){
        if(!paused){
            if(CampaignSave.Notice!=null){
                GUI.depth=-600;
                var r=new Rect(Screen.width*.5f-108,12,216,35);
                Box(r,Ink,9);Text(r,CampaignSave.Notice,15,Mint);
            }
            return;
        }
        if(awards){if(Achievements.DrawGallery())awards=false;return;}
        if(guide!=null){if(guide.Draw())guide=null;return;}
        GUI.depth=-500;
        float w=Screen.width,h=Screen.height;
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-opened)/.16f);
        Box(new Rect(0,0,w,h),new Color(.01f,.045f,.08f,.73f));
        var old=GUI.matrix;
        float scale=Mathf.Min(1.15f,w/460,h/595);
        GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f-198*scale,h*.5f-276*scale+18*(1-t),0),Quaternion.identity,Vector3.one*scale);
        Box(new Rect(0,6,396,552),new Color(0,0,0,.32f),22);
        Box(new Rect(0,0,396,552),Ink,22);
        Box(new Rect(170,24,56,56),Mint,28);
        for(int i=0;i<2;i++)Box(new Rect(187+i*15,40,7,24),Ink,2);
        Text(new Rect(0,88,396,50),"Game paused",34,Color.white);
        Text(new Rect(0,137,396,27),"LEVEL "+level,16,Mint);
        int action=-1;
        for(int i=0;i<Choices.Length;i++){
            var rect=new Rect(32,172+i*55,332,48);
            if(i==1 && CampaignSave.IsReplay){
                Text(rect,"Replay  /  Saving off",16,Pale);
                continue;
            }
            bool hover=rect.Contains(Event.current.mousePosition);
            Box(rect,i==0?(hover?Color.white:Mint):(hover?new Color(.15f,.34f,.42f):Slate),11);
            Text(rect,Choices[i],19,i==0?Ink:Color.white);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))action=i;
        }
        Text(new Rect(0,501,396,30),CampaignSave.Notice??"ESC    /    Resume game",14,Pale);
        GUI.matrix=old;
        if(action==0)Resume();
        if(action==1)SaveGame();
        if(action==2)Restart();
        if(action==3)MainMenu();
        if(action==4)OpenGuide();
        if(action==5)OpenAwards();
    }
}
