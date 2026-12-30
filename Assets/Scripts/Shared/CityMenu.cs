using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public sealed class CityMenu : MonoBehaviour
{
    static readonly Color Mint=new Color32(79,244,181,255), Navy=new Color32(6,27,44,255),
        Pale=new Color32(189,217,224,255);
    RectTransform canvas,home,popup,logo;
    MenuCity city;
    TMP_FontAsset font;
    AudioSource music,fx,wind;
    AudioClip tap;
    CanvasGroup group;
    Image black;
    Texture2D fade;
    float start;
    bool leaving;
    Button selected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Boot(){
        AudioListener.volume=PlayerPrefs.GetFloat("TF.Effects",1);
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Level1_PollutedCity")return;
        new GameObject("TRASHFORM Main Menu",typeof(RectTransform)).AddComponent<CityMenu>();
    }

    RectTransform Box(Transform parent,string name,float x,float y,float w,float h,Color color=default){
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        if(color.a>0){var im=r.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;}
        return r;
    }
    void Fill(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    TMP_Text Label(Transform p,string value,float x,float y,float w,float h,float size,Color color,bool bold=false){
        var t=Box(p,"Type",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSize=size;t.text=value;t.color=color;t.raycastTarget=false;
        t.alignment=TextAlignmentOptions.Left;t.textWrappingMode=TextWrappingModes.NoWrap;
        if(bold)t.fontStyle=FontStyles.Bold;
        return t;
    }
    Button Action(Transform p,string title,float x,float y,float width,UnityEngine.Events.UnityAction action,bool primary=false){
        var r=Box(p,title,x,y,width,primary?62:51,primary?Mint:new Color(.06f,.18f,.25f,.86f));
        var im=r.GetComponent<Image>();im.raycastTarget=true;
        var button=r.gameObject.AddComponent<Button>();button.targetGraphic=im;
        var palette=button.colors;palette.highlightedColor=palette.selectedColor=primary?new Color(1.6f,1,1.2f):new Color(1.4f,2,1.7f);
        palette.fadeDuration=.14f;button.colors=palette;
        var text=Label(r,title,20,0,width-40,r.sizeDelta.y,primary?23:19,primary?Navy:Color.white,true);
        if(width<110){text.alignment=TextAlignmentOptions.Center;text.fontSize=20;}
        else {
            var mark=Label(r,">",width-42,0,32,r.sizeDelta.y,24,primary?Navy:Mint,true);
            mark.alignment=TextAlignmentOptions.Center;
        }
        button.onClick.AddListener(()=>{if(leaving)return;fx.PlayOneShot(tap,.24f);action();});
        return button;
    }
    AudioSource Loop(string path,float gain,bool isMusic=false){
        var source=gameObject.AddComponent<AudioSource>();source.clip=Resources.Load<AudioClip>(path);
        source.loop=true;source.volume=gain;source.ignoreListenerVolume=isMusic;source.Play();return source;
    }
    void Awake(){
        Time.timeScale=0;start=Time.unscaledTime;
        font=FindFirstObjectByType<WasteScoreManager>().wasteScoreText.font;
        city=new GameObject("Title street").AddComponent<MenuCity>();
        canvas=(RectTransform)transform;
        var c=gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=32000;
        var s=gameObject.AddComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution=new Vector2(1280,720);s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        group=gameObject.AddComponent<CanvasGroup>();
        fx=gameObject.AddComponent<AudioSource>();tap=Resources.Load<AudioClip>("Menu/Select");
        music=Loop("Menu/Dawn",PlayerPrefs.GetFloat("TF.Music",.6f)*.32f,true);
        wind=Loop("Recycling/Yard",.068f);
        var bg=Box(canvas,"Skyline shade",0,0,0,0);Fill(bg);
        fade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<256;i++){
            float a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(60,176,i));
            fade.SetPixel(i,0,new Color(.013f,.075f,.141f,.98f*a));
        }
        fade.Apply();bg.gameObject.AddComponent<RawImage>().texture=fade;
        home=Box(canvas,"Navigation",76,0,510,684);
        home.anchorMin=home.anchorMax=new Vector2(0,.5f);home.pivot=new Vector2(0,.5f);home.anchoredPosition=new Vector2(76,0);
        logo=Box(home,"Wordmark",0,46,550,151);
        Box(logo,"Signal",2,8,40,4,Mint);
        var heading=Label(logo,"CITY RECOVERY   /   01",56,0,400,20,14,Mint,true);heading.characterSpacing=4;
        var nameplate=Label(logo,"TRASH<color=#50F2B2>FORM</color>",-4,21,585,88,76,Color.white,true);
        nameplate.characterSpacing=-4;nameplate.fontStyle|=FontStyles.Italic;
        Label(logo,"Clean today. Transform tomorrow.",2,110,470,38,23,Pale);
        selected=Action(home,"Start Game",0,239,316,()=>StartCoroutine(Launch()),true);
        Action(home,"Settings",0,315,316,Settings);
        Action(home,"How to Play",0,376,316,Guide);
        Action(home,"Credits",0,437,316,Credits);
        Action(home,"Exit Game",0,498,316,Exit);
        Box(home,"Baseline",0,602,316,2,new Color(.4f,.7f,.75f,.36f));
        Label(home,"TRASHFORM     /     V "+Application.version,0,618,480,25,14,Pale,true);
        black=Box(canvas,"Fade",0,0,0,0,Color.black).GetComponent<Image>();Fill(black.rectTransform);
        black.raycastTarget=false;
    }
    IEnumerator Start(){
        yield return null;
        var hud=GameObject.Find("TRASHFORM HUD");
        if(hud)hud.GetComponent<Canvas>().enabled=false;
        selected.Select();
    }
    void Update(){
        if(leaving)return;
#if UNITY_EDITOR
        if(UnityEditor.ShaderUtil.anythingCompiling && Time.unscaledTime-start<.8f)start=Time.unscaledTime;
#endif
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.9f);
        logo.anchoredPosition=new Vector2(-65*(1-t),-46);
        black.color=new Color(0,0,0,1-t);
        if(Input.GetKeyDown(KeyCode.Escape)){if(popup)Close();else Exit();}
    }

    RectTransform Dialog(string title){
        home.gameObject.SetActive(false);
        popup=Box(canvas,"Overlay",0,0,0,0,new Color(.01f,.05f,.12f,.72f));Fill(popup);
        var p=Box(popup,"Dialog",0,0,640,484,Navy);p.anchorMin=p.anchorMax=p.pivot=Vector2.one*.5f;p.anchoredPosition=Vector2.zero;
        Box(p,"Accent",0,0,640,5,Mint);
        Label(p,title,40,28,560,58,36,Color.white,true);
        Action(p,"Back",40,392,200,Close).Select();return p;
    }
    void Close(){
        if(popup)Destroy(popup.gameObject);
        popup=null;home.gameObject.SetActive(true);selected.Select();PlayerPrefs.Save();
    }
    void Settings(){
        var p=Dialog("Settings");
        void Row(string id,int y,System.Func<string> read,System.Action<int> change){
            Label(p,id,40,y,240,51,21,Pale,true);
            var val=Label(p,read(),324,y,200,51,20,Mint,true);val.alignment=TextAlignmentOptions.Center;
            Action(p,"-",254,y,64,()=>{change(-1);val.text=read();});
            Action(p,"+",532,y,64,()=>{change(1);val.text=read();});
        }
        float m=PlayerPrefs.GetFloat("TF.Music",.6f);
        Row("Menu music",106,()=>Mathf.RoundToInt(m*100)+"%",d=>{
            m=Mathf.Clamp01(m+d*.1f);music.volume=m*.32f;PlayerPrefs.SetFloat("TF.Music",m);});
        Row("Sound effects",171,()=>Mathf.RoundToInt(AudioListener.volume*100)+"%",d=>{
            AudioListener.volume=Mathf.Clamp01(AudioListener.volume+d*.1f);PlayerPrefs.SetFloat("TF.Effects",AudioListener.volume);});
        bool full=Screen.fullScreen;
        Row("Fullscreen",236,()=>full?"On":"Off",d=>Screen.fullScreen=full=d>0);
        Row("Graphics",301,()=>QualitySettings.names[QualitySettings.GetQualityLevel()],d=>
            QualitySettings.SetQualityLevel(Mathf.Clamp(QualitySettings.GetQualityLevel()+d,0,QualitySettings.names.Length-1)));
    }
    void Guide(){
        var p=Dialog("How to Play");
        Label(p,"01    CLEAN THE CITY",40,101,560,34,18,Mint,true);
        Label(p,"WASD to move, Space to jump. Collect 25 items.\nE to clear 3 drains, rescue 2 dogs and take the washer.\nPress E at 3 dirty streets and hold left click to spray.",40,132,560,84,19,Color.white);
        Label(p,"02    RECYCLE",40,221,560,34,18,Mint,true);
        Label(p,"Press E to pick up. Aim and left-click to throw.\nQ drops an item. Sort everything in two minutes.\nPress E at the belt, then at all four machines.",40,260,560,100,21,Color.white);
    }
    void Credits(){
        var p=Dialog("Credits");
        Label(p,"TRASHFORM",40,116,520,48,26,Mint,true);
        Label(p,"Game design, art and development\nTRASHFORM team\n\nBuilt with Unity and Blender",40,170,540,170,22,Color.white);
    }
    void Exit(){
        var p=Dialog("Exit Game");
        Label(p,"Leave TRASHFORM?",40,130,550,64,27,Pale);
        Action(p,"Exit",390,392,206,()=>{
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        },true);
    }
    IEnumerator Launch(){
        leaving=true;group.interactable=false;black.transform.SetAsLastSibling();
        float initial=music.volume;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime*1.5f){
            black.color=new Color(0,0,0,t);music.volume=initial*(1-t);wind.volume=.068f*(1-t);
            yield return null;
        }
        city.Restore();
        var hud=GameObject.Find("TRASHFORM HUD");if(hud)hud.GetComponent<Canvas>().enabled=true;
        Time.timeScale=1;OpeningCinematic.StartOpening();Destroy(gameObject);
    }
    void OnDestroy(){if(fade)Destroy(fade);}
}

