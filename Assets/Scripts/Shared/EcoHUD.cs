using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

// Coordinates are in a 1280 x 720 reference canvas, measured from the top left.
public sealed class EcoHUD : MonoBehaviour
{
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
    static readonly Color Ink=Hex("092239F5"), Mint=Hex("57EFBA"), Dim=Hex("B5CDDB"),
        Track=Hex("26445C"), Gold=Hex("FFD363"), Coral=Hex("FF747D");
    static readonly Color[] Types={Hex("64BCFF"),Gold,Coral,Mint};
    static readonly string[] Names={"Plastic","Paper","Metal","Glass"};
    readonly List<Object> assets=new();
    Sprite pill,star,heart;
    RectTransform canvas,card,bar,modal;
    TMP_Text title,objective,count,clock,points;
    readonly TMP_Text[] rows=new TMP_Text[6];
    readonly int[] sorted=new int[4], totals=new int[4];
    Image[] hearts;
    WasteSortingManager manager;
    FactoryEntrance gate;
    RecyclingConveyor belt;
    float target,shown;
    int lastTime=-1, lastFinished=-1;
    bool factory;
    TMP_FontAsset font;

    public static Texture2D ShapeTexture(int kind)
    {
        const int n=96;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var colors=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++)
        {
            float u=(x-47.5f)/48, v=(y-47.5f)/48;
            float d=1-Mathf.Sqrt(u*u+v*v);
            if(kind==1){
                float a=Mathf.Repeat(Mathf.Atan2(u,v)+Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5;
                d=.47f-Mathf.Sqrt(u*u+v*v)*Mathf.Cos(1.08f-Mathf.Abs(a));
            }
            if(kind==2){
                v=v*1.14f+.15f;
                d=.76f-u*u-Mathf.Pow(v-.61f*Mathf.Sqrt(Mathf.Abs(u)),2);
            }
            colors[y*n+x]=new Color(1,1,1,Mathf.Clamp01(d*48));
        }
        tex.SetPixels32(colors);tex.Apply(false,true);
        return tex;
    }
    Sprite Shape(int kind){
        var tex=ShapeTexture(kind);
        int n=tex.width;
        var sprite=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
            kind==0?Vector4.one*47:Vector4.zero);
        assets.Add(sprite);assets.Add(tex);return sprite;
    }

    RectTransform Box(Transform parent,string id,float x,float y,float w,float h,Color tint,float radius=12,Sprite icon=null)
    {
        var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        if(tint.a>0){
            var im=r.gameObject.AddComponent<Image>();im.color=tint;im.raycastTarget=false;
            if(icon) im.sprite=icon;
            else if(radius>0){im.sprite=pill;im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=47/radius;}
        }
        return r;
    }

    TMP_Text Text(RectTransform p,string value,float x,float y,float w,float h,int size,Color c,TextAlignmentOptions align=TextAlignmentOptions.Left)
    {
        var t=Box(p,"Label",x,y,w,h,Color.clear).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.text=value;t.fontSize=size;t.color=c;t.fontStyle=FontStyles.Bold;
        t.alignment=align;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.NoWrap;
        return t;
    }

    public void Build(TMP_Text old, WasteSortingManager level=null)
    {
        manager=level;font=old.font;
        pill=Shape(0);star=Shape(1);heart=Shape(2);
        canvas=Box(null,"TRASHFORM HUD",0,0,0,0,Color.clear);
        var c=canvas.gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=20;
        var scaler=c.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        card=Box(canvas,"Mission",24,24,272,manager?218:286,Ink,18);
        title=Text(card,manager?"02   /   SORT WASTE":"01   /   CLEAN CITY",20,12,234,22,15,Mint);
        objective=Text(card,manager?"Sorted":"Collected",20,35,130,34,24,Color.white);
        count=Text(card,"",144,35,108,34,24,Color.white,TextAlignmentOptions.Right);
        Box(card,"Track",20,79,232,8,Track,4);
        bar=Box(card,"Progress",20,79,0,8,Mint,4);
        if(!manager){
            Text(card,"Drains cleared",20,98,174,26,19,Color.white);
            rows[0]=Text(card,"0 / 3",186,98,66,26,19,Mint,TextAlignmentOptions.Right);
            rows[1]=Text(card,"",20,126,234,26,16,Dim);
            Box(card,"Divider",20,155,232,1,Track);
            Text(card,"Dogs rescued",20,161,174,26,19,Color.white);
            rows[2]=Text(card,"0 / 2",186,161,66,26,19,Mint,TextAlignmentOptions.Right);
            rows[3]=Text(card,"",20,188,234,26,16,Dim);
            Box(card,"Divider",20,217,232,1,Track);
            Text(card,"Streets washed",20,223,174,26,19,Color.white);
            rows[4]=Text(card,"0 / 3",186,223,66,26,19,Mint,TextAlignmentOptions.Right);
            rows[5]=Text(card,"",20,249,234,26,16,Dim);
            return;
        }
        gate=FindFirstObjectByType<FactoryEntrance>();

        for(int i=0;i<4;i++){
            int y=98+27*i;
            Box(card,Names[i],20,y+7,10,10,Types[i],5);
            Text(card,Names[i],40,y,115,24,17,Dim);
            rows[i]=Text(card,"",148,y,104,24,17,Color.white,TextAlignmentOptions.Right);
        }
        var timer=Box(canvas,"Time",0,24,152,62,Ink,18);
        Anchor(timer,.5f);
        clock=Text(timer,"",0,0,152,62,32,Color.white,TextAlignmentOptions.Center);
        var stats=Box(canvas,"Score and lives",-24,24,218,88,Ink,18);Anchor(stats,1);
        Text(stats,"SCORE",20,11,80,29,16,Dim);
        points=Text(stats,"0",99,9,99,32,24,Color.white,TextAlignmentOptions.Right);
        hearts=new Image[manager.maxLives];
        for(int i=0;i<hearts.Length;i++)
            hearts[i]=Box(stats,"Life",18+i*182f/hearts.Length,44,29,29,Coral,0,heart).GetComponent<Image>();
    }

    static void Anchor(RectTransform r,float x){
        var pos=r.anchoredPosition;
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(x,1);r.anchoredPosition=pos;
    }
    public void SetTotals(Dictionary<WasteType,int> values){
        foreach(var pair in values)totals[(int)pair.Key]=pair.Value;
        Refresh();
    }
    public void Record(WasteType type){sorted[(int)type]++;}
    public void WashStatus(int done,string hint,bool washing){
        if(card.gameObject.activeSelf==washing)card.gameObject.SetActive(!washing);
        rows[4].text=done+" / 3";
        rows[5].text=hint;
    }
    public void PetStatus(int saved,string hint,bool rescuing){
        if(card.gameObject.activeSelf==rescuing)card.gameObject.SetActive(!rescuing);
        rows[2].text=saved+" / 2";
        rows[3].text=hint;
    }
    public void DrainStatus(int cleared,string hint,bool cleaning){
        if(card.gameObject.activeSelf==cleaning)card.gameObject.SetActive(!cleaning);
        rows[0].text=cleared+" / "+DrainCleaning.Count;
        rows[1].text=hint;
    }
    public void SetCount(int done,int total){
        count.text=done+" / "+total;
        target=total>0?Mathf.Clamp01((float)done/total):0;
    }
    public void Refresh(){
        points.text=manager.score.ToString();
        for(int i=0;i<hearts.Length;i++)hearts[i].color=i<manager.currentLives?Coral:Track;
        SetCount(manager.sortedWasteItems,manager.totalWasteItems);
        for(int i=0;i<4;i++){
            rows[i].text=sorted[i]+" / "+totals[i];
            rows[i].color=sorted[i]==totals[i]&&totals[i]>0?Mint:Color.white;
        }
    }
    void Start(){ if(manager) belt=FindFirstObjectByType<RecyclingConveyor>(); }

    void Update(){
        if(!canvas||modal)return;
        if(manager){
            int seconds=Mathf.CeilToInt(manager.SecondsLeft);
            if(seconds!=lastTime){
                clock.text=$"{seconds/60:00}:{seconds%60:00}";
                clock.color=seconds<=30?Coral:Color.white;lastTime=seconds;
            }
            if(belt && belt.Running)clock.transform.parent.gameObject.SetActive(false);
            if(gate && gate.Unlocked){
                if(!factory){
                    factory=true;title.text="02   /   RECYCLING";
                    objective.text="Machines";
                    shown=0;clock.transform.parent.gameObject.SetActive(false);
                }
                var delivery=gate.Delivery;
                if(delivery){
                    title.text="02   /   LOADING ZONE";
                    objective.text="Pallets";
                    SetCount(delivery.Delivered,4);
                }else if(lastFinished!=gate.Finished){
                    lastFinished=gate.Finished;
                    SetCount(lastFinished,4);
                }
                for(int i=0;i<4;i++){
                    rows[i].text=delivery?delivery.Status(i):gate.Stage(i);
                    rows[i].color=rows[i].text=="Fault"?Coral:rows[i].text=="Done"?Mint:Dim;
                }
            }
        }
        shown=Mathf.MoveTowards(shown,target,Time.unscaledDeltaTime*1.8f);
        bar.sizeDelta=new Vector2(232*shown,8);
    }

    void ButtonAt(RectTransform p,string text,int x,bool primary,UnityEngine.Events.UnityAction action){
        var r=Box(p,text,x,365,197,54,primary?Mint:Track,14);
        var im=r.GetComponent<Image>();im.raycastTarget=true;
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);
        Text(r,text,0,0,197,54,19,primary?Ink:Color.white,TextAlignmentOptions.Center);
    }
    void Load(string scene,bool clear){
        if(clear && WasteInventoryManager.Instance)WasteInventoryManager.Instance.ClearInventory();
        Time.timeScale=1;
        LevelLoading.Load(scene);
    }
    public void Complete(int total,bool failed=false){
        if(modal)return;
        int mistakes=manager ? Mathf.Max(0,manager.maxLives-manager.currentLives) : 0;
        if(manager && !failed)CampaignSave.Recycled(sorted,mistakes,gate && gate.AllDone?4:0,gate && gate.Delivery?gate.Delivery.Delivered:0);
        foreach(Transform child in canvas)child.gameObject.SetActive(false);
        modal=Box(canvas,"Results",0,0,0,0,Hex("031626C9"),0);
        modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;modal.offsetMin=modal.offsetMax=Vector2.zero;
        modal.GetComponent<Image>().raycastTarget=true;
        var p=Box(modal,"Summary",0,0,474,450,Hex("0B253C"),26);
        p.anchorMin=p.anchorMax=p.pivot=Vector2.one*.5f;p.anchoredPosition=Vector2.zero;
        int stars=failed?0:CampaignSave.SortingStars(mistakes);
        Text(p,manager?"LEVEL 02    /    RECYCLING":"LEVEL 01    /    CITY CLEANUP",0,22,474,26,16,Mint,TextAlignmentOptions.Center);
        Text(p,failed?"Try again":manager?"Recycling hero!":"City cleaned!",0,48,474,54,38,Color.white,TextAlignmentOptions.Center);
        var icons=new RectTransform[3];
        for(int i=0;i<3;i++){
            int size=i==1?78:62;
            var r=Box(p,"Star",237+(i-1)*82,148+(i==1?-6:5),size,size,i<stars?Gold:Track,0,star);
            r.pivot=Vector2.one*.5f;r.localScale=Vector3.zero;icons[i]=r;
        }
        var block=Box(p,"Stats",32,200,410,143,Hex("14344D"),16);
        void Row(int i,string name,string value){
            Text(block,name,20,10+31*i,234,30,18,Dim);
            Text(block,value,246,10+31*i,144,30,18,Color.white,TextAlignmentOptions.Right);
        }
        if(manager){
            Row(0,"Waste sorted",manager.sortedWasteItems+" / "+total);
            Row(1,"Final score",manager.score.ToString());
            Row(2,"Lives left",manager.currentLives+" / "+manager.maxLives);
            if(gate && gate.Delivery) Row(3,"Pallets delivered",gate.Delivery.Delivered+" / 4");
            else Row(3,"Machines",(gate?gate.Finished:0)+" / 4");
        }else{
            Row(0,"Waste collected",total+" / "+total);
            Row(1,"Drains cleared","3 / 3");
            Row(2,"Dogs rescued","2 / 2");
            Row(3,"Streets washed","3 / 3");
        }
        ButtonAt(p,"Replay",32,false,()=>Load(SceneManager.GetActiveScene().name,!manager));
        if(!failed && !CampaignSave.IsReplay) ButtonAt(p,"Next Level",245,true,()=>
        {
            if(manager) CargoMission.Dispatch(sorted);
            Load(manager?"Level3_Rebuild":"Level2_Recycle",false);
        });
        else ButtonAt(p,"Main Menu",245,true,()=>PauseMenu.ReturnToStart(true));
        Time.timeScale=0;
        StartCoroutine(Celebrate(p,icons,stars));
    }

    System.Collections.IEnumerator Celebrate(RectTransform p,RectTransform[] icons,int stars){
        var pieces=new RectTransform[stars>0?64:0];
        for(int i=0;i<pieces.Length;i++){
            pieces[i]=Box(modal,"Confetti",0,0,7,15,Types[i%4],2);
            pieces[i].SetAsFirstSibling();
        }
        for(float t=0;t<3.5f;t+=Time.unscaledDeltaTime){
            p.localScale=Vector3.one*Mathf.SmoothStep(.82f,1,t*4);
            for(int i=0;i<3;i++){
                float f=Mathf.Clamp01((t-.15f-i*.16f)*4);
                icons[i].localScale=Vector3.one*(f+.24f*Mathf.Sin(f*Mathf.PI));
            }
            for(int i=0;i<pieces.Length;i++){
                pieces[i].anchoredPosition=new Vector2(modal.rect.width*((i*37)%64)/64+25*Mathf.Sin(4*t+i),
                    modal.rect.height*(.08f+i%9*.065f-t*(.55f+.06f*(i%6))));
                pieces[i].localRotation=Quaternion.Euler(0,0,i*27+t*185);
            }
            yield return null;
        }
        foreach(var piece in pieces)Destroy(piece.gameObject);
    }

    void OnDestroy(){
        if(modal && !LevelLoading.Busy)Time.timeScale=1;
        if(canvas)Destroy(canvas.gameObject);
        foreach(var asset in assets)Destroy(asset);
    }
}
