using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LevelLoading : MonoBehaviour
{
    static LevelLoading active;
    static int nextTip;
    static readonly string[] Titles={"Polluted City","Recycling Centre","City Rebuild"};
    static readonly string[] Lines={"Clear the streets. Bring the city back to life.","Sort the waste. Recover useful materials.","Deliver supplies. Restore the neighbourhood."};
    static readonly string[] Tips={
        "Keep litter out of drains so rainwater can flow freely.",
        "Empty bottles and cans before putting them in recycling bins.",
        "Repairing furniture keeps useful materials out of landfills.",
        "Reuse boxes for storage before recycling them.",
        "Carry a refillable bottle to cut down on single-use plastic."
    };
    static readonly Color Mint=new Color32(87,239,186,255), Pale=new Color32(201,227,236,255);
    Texture2D view,shade;
    GUIStyle style;
    float start,progress,opacity;
    int index,tip;
    bool previousPause;
    AsyncOperation operation;
    public static bool Busy=>active!=null;

    // The menu already shares Level 1's scene. Keep its restored state intact.
    public static void RevealCity()=>Begin("Level1_PollutedCity",false);
    public static void Load(string scene)=>Begin(scene,true);

    static void Begin(string scene,bool reload){
        if(Busy)return;
        if(reload && !Application.CanStreamedLevelBeLoaded(scene)){
            Debug.LogError("Scene missing from build: "+scene);
            return;
        }
        var root=new GameObject("TRASHFORM Loading",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=short.MaxValue;
        var blocker=new GameObject("Input shield",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        blocker.transform.SetParent(root.transform,false);
        blocker.color=Color.clear;
        blocker.rectTransform.anchorMin=Vector2.zero;
        blocker.rectTransform.anchorMax=Vector2.one;
        blocker.rectTransform.offsetMin=blocker.rectTransform.offsetMax=Vector2.zero;
        active=root.AddComponent<LevelLoading>();
        active.index=scene=="Level3_Rebuild"?2:scene=="Level2_Recycle"?1:0;
        active.StartCoroutine(active.Run(reload?scene:null));
    }

    IEnumerator Run(string scene){
        previousPause=AudioListener.pause;
        AudioListener.pause=true;
        Time.timeScale=0;
        view=Resources.Load<Texture2D>("Loading/LoadView"+(index+1));
        shade=new Texture2D(1,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<128;y++){
            float v=y/127f;
            float alpha=.12f+.86f*(1-Mathf.SmoothStep(0,1,v/.68f))+.58f*Mathf.Pow(v,9);
            shade.SetPixel(0,y,new Color(.012f,.066f,.118f,alpha));
        }
        shade.Apply();
        tip=nextTip++%Tips.Length;
        start=Time.unscaledTime;
        yield return null;
        if(scene!=null){
            operation=SceneManager.LoadSceneAsync(scene);
            operation.allowSceneActivation=false;
        }
        // Smooth the display across the minimum viewing time, never outrun Unity.
        while(true){
            float elapsed=Time.unscaledTime-start;
            opacity=Mathf.SmoothStep(0,1,elapsed/.24f);
            float ready=operation==null?1:Mathf.Clamp01(operation.progress/.9f);
            progress=.95f*Mathf.Min(ready,Mathf.Clamp01(elapsed/2f));
            if(elapsed>=2 && ready>=1)break;
            yield return null;
        }
        if(operation!=null){
            operation.allowSceneActivation=true;
            yield return operation;
        }
        Time.timeScale=0;
        progress=1;
        yield return new WaitForSecondsRealtime(.16f);
        for(float t=0;t<1;t+=Time.unscaledDeltaTime/.36f){
            opacity=1-Mathf.SmoothStep(0,1,t);
            yield return null;
        }
        Destroy(gameObject);
    }
    void OnDestroy(){
        if(shade)Destroy(shade);
        if(active!=this)return;
        if(operation!=null && !operation.isDone)operation.allowSceneActivation=true;
        AudioListener.pause=previousPause;
        Time.timeScale=1;
        active=null;
    }
    void Text(Rect r,string value,int size,Color tint,bool right=false,bool bold=true){
        style??=new GUIStyle(GUI.skin.label){padding=new RectOffset()};
        style.fontSize=size;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        style.alignment=right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        style.normal.textColor=tint;
        GUI.Label(r,value,style);
    }
    void OnGUI(){
        GUI.depth=-20000;
        var ev=Event.current;
        if(ev.isMouse || ev.isKey){ev.Use();return;}
        if(ev.type!=EventType.Repaint)return;
        float w=Screen.width,h=Screen.height,s=Mathf.Min(w/1280,h/720);
        float elapsed=Time.unscaledTime-start;
        var color=GUI.color;
        var matrix=GUI.matrix;
        GUI.color=new Color(1,1,1,opacity);
        if(view)GUI.DrawTexture(new Rect(0,0,w,h),view,ScaleMode.ScaleAndCrop);
        GUI.DrawTexture(new Rect(0,0,w,h),shade);
        GUI.matrix=Matrix4x4.TRS(new Vector3((w-1280*s)/2,(h-720*s)/2,0),Quaternion.identity,Vector3.one*s);
        Text(new Rect(76,46,370,48),"TRASHFORM",32,Mint);
        Text(new Rect(950,46,254,48),"LEVEL   0"+(index+1),23,Color.white,true);
        Text(new Rect(76,398,1100,84),Titles[index],64,Color.white);
        Text(new Rect(78,482,990,44),Lines[index],26,Pale,false,false);
        Text(new Rect(1040,495,164,48),Mathf.FloorToInt(progress*100)+"%",30,Mint,true);
        GUI.DrawTexture(new Rect(78,560,1126,10),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.2f,.32f,.41f),0,5);
        if(progress>0)GUI.DrawTexture(new Rect(78,560,1126*progress,10),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Mint,0,5);
        Text(new Rect(78,601,110,42),"ECO TIP",20,Mint);
        Text(new Rect(193,601,1010,42),Tips[(tip+(int)(elapsed/5))%Tips.Length],22,Pale,false,false);
        GUI.color=color;
        GUI.matrix=matrix;
    }
}
