using System.Collections.Generic;
using UnityEngine;

// Persisted bit positions. Append future badges without reordering existing IDs.
public enum Badge { CityCleaner, DrainMaster, AnimalHero, StreetHero, SortingMaster,
    SpeedRecycler, FactoryEngineer, ForkliftExpert, DeliveryHero, GreenArchitect, PlanetHero }

public sealed class Achievements : MonoBehaviour
{
    static string key="TF.Achievements.v1";
    static Achievements live;
    static readonly string[] Names={"City Cleaner","Drain Master","Animal Hero","Street Hero",
        "Sorting Master","Speed Recycler","Factory Engineer","Forklift Expert","Delivery Hero","Green Architect","Planet Hero"};
    static readonly string[] Details={"Collect all 25 waste items","Clear all 3 blocked drains","Rescue both dogs","Wash all 3 streets",
        "Sort 25 items without a mistake","Sort all 25 items in 60 seconds","Run all 4 recycling machines","Deliver all 4 pallets",
        "Deliver all 4 material packages","Complete all 5 rebuild missions","Finish the full campaign"};
    static readonly Color Ink=new Color32(6,27,43,255), Slate=new Color32(19,49,67,255),
        Gold=new Color32(255,204,86,255), Mint=new Color32(87,239,186,255), Grey=new Color32(149,174,188,255);
    readonly Queue<int> pending=new Queue<int>();
    AudioSource sound;
    int current=-1;
    float age;
    static GUIStyle label;

    public static int Mask=>PlayerPrefs.GetInt(key,0);
    public static int Count{
        get{
            int count=0,mask=Mask;
            for(int i=0;i<Names.Length;i++)count+=(mask>>i)&1;
            return count;
        }
    }
    public static string Title=>Count switch {
        <3=>"Eco Beginner",<6=>"Eco Warrior",<9=>"City Guardian",<11=>"Green Champion",_=>"Planet Savior"
    };
    public static void ClearNotifications(){
        if(!live)return;
        live.pending.Clear();
        live.current=-1;
        live.sound.Stop();
    }
    public static void Award(Badge badge){
#if UNITY_EDITOR
        if(CampaignSave.PreviewingEnding)return;
#endif
        int bit=1<<(int)badge,mask=Mask;
        if((mask&bit)!=0)return;
        PlayerPrefs.SetInt(key,mask|bit);
        PlayerPrefs.Save();
        if(!live){
            var root=new GameObject("TRASHFORM Achievements");
            DontDestroyOnLoad(root);
            live=root.AddComponent<Achievements>();
            live.sound=root.AddComponent<AudioSource>();
            live.sound.playOnAwake=false;
            live.sound.clip=Resources.Load<AudioClip>("Recycling/Victory");
            live.sound.volume=.22f;
        }
        live.pending.Enqueue((int)badge);
    }
    public static void Sorted(int items,bool perfect,float elapsed){
        if(items!=25)return;
        if(perfect)Award(Badge.SortingMaster);
        if(elapsed<=60)Award(Badge.SpeedRecycler);
    }
    void Update(){
        if(AudioListener.pause || LevelLoading.Busy)return;
        if(current>=0){
            age+=Time.unscaledDeltaTime;
            if(age<3)return;
            current=-1;
        }
        if(pending.Count==0)return;
        current=pending.Dequeue();
        age=0;
        if(sound.clip)sound.Play();
    }
    static void Box(float x,float y,float w,float h,Color c,float radius=8){
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    static void Text(float x,float y,float w,float h,string text,int size,Color color,bool bold=true,bool center=false){
        label??=new GUIStyle(GUI.skin.label){padding=new RectOffset()};
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.fontSize=size;
        label.normal.textColor=color;
        GUI.Label(new Rect(x,y,w,h),text,label);
    }
    public static void Medal(float x,float y,bool won){
        Color c=won?Gold:Grey;
        Box(x,y,54,54,c,27);
        Box(x+3,y+3,48,48,Ink,24);
        if(won){
            Box(x+11,y+15,32,13,c,6);
            Box(x+14,y+17,26,8,Ink,4);
            Box(x+17,y+14,20,18,c,9);
            Box(x+17,y+14,20,6,c,1);
            Box(x+25,y+29,4,9,c,1);
            Box(x+18,y+37,18,4,c,2);
        }else{
            Box(x+18,y+12,18,22,c,9);
            Box(x+22,y+16,10,13,Ink,5);
            Box(x+14,y+23,26,17,c,4);
            Box(x+25,y+28,4,7,Ink,2);
        }
    }
    void OnGUI(){
        if(current<0 || AudioListener.pause || LevelLoading.Busy)return;
        GUI.depth=-1000;
        if(Event.current.type!=EventType.Repaint)return;
        var matrix=GUI.matrix;
        var tint=GUI.color;
        float s=Mathf.Min(Screen.width/1080f,Screen.height/640f);
        float t=Mathf.SmoothStep(0,1,Mathf.Min(age,3-age)/.32f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width-408*s*t,22*s,0),Quaternion.identity,Vector3.one*s);
        GUI.color=new Color(1,1,1,t);
        Box(0,0,388,104,Ink,16);
        Box(0,16,5,72,Gold);
        Medal(20,25,true);
        Text(90,10,290,23,"ACHIEVEMENT UNLOCKED",14,Gold);
        Text(90,32,290,35,Names[current],24,Color.white);
        Text(90,66,296,26,Details[current],16,Color.white,false);
        GUI.color=tint;
        GUI.matrix=matrix;
    }
    public static bool DrawGallery(){
        GUI.depth=-800;
        var matrix=GUI.matrix;
        float w=Screen.width,h=Screen.height,s=Mathf.Min(w/1050,h/724);
        Box(0,0,w,h,new Color(.01f,.04f,.08f,.85f),0);
        GUI.matrix=Matrix4x4.TRS(new Vector3(w/2-500*s,h/2-342*s,0),Quaternion.identity,Vector3.one*s);
        Box(0,0,1000,684,Ink,20);
        Text(36,22,530,50,"Achievements",36,Color.white);
        Text(38,77,198,28,Count+" / "+Names.Length+"   UNLOCKED",17,Mint);
        Box(235,86,430,10,Slate);
        if(Count>0)Box(235,86,430f*Count/Names.Length,10,Gold);
        Box(700,28,264,76,Slate);
        Text(700,34,264,23,"PLAYER TITLE",14,Mint,true,true);
        Text(700,56,264,38,Title,24,Gold,true,true);
        int mask=Mask;
        for(int i=0;i<Names.Length;i++){
            int x=36+(i/6)*470,y=124+(i%6)*82;
            bool won=(mask&(1<<i))!=0;
            Box(x,y,458,74,Slate,12);
            Medal(x+12,y+10,won);
            Text(x+82,y+6,360,33,Names[i],22,won?Gold:Grey);
            Text(x+82,y+38,366,28,Details[i],18,Color.white,false);
        }
        Text(508,542,456,48,"Replay a level to earn missed badges.",18,Mint,false);
        var back=new Rect(36,620,156,46);
        Box(back.x,back.y,back.width,back.height,back.Contains(Event.current.mousePosition)?Color.white:Mint);
        Text(36,620,156,46,"Back",19,Ink,true,true);
        bool close=GUI.Button(back,GUIContent.none,GUIStyle.none);
        GUI.matrix=matrix;
        return close;
    }
}
