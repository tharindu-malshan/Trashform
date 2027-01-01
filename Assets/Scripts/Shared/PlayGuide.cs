using UnityEngine;

// Drawn by the active menu so that opening the guide never changes the pause state.
public sealed class PlayGuide
{
    static readonly Color Ink=new Color32(6,27,43,255), Mint=new Color32(87,239,186,255),
        Pale=new Color32(189,218,230,255), Slate=new Color32(20,51,69,255);
    static readonly string[] Titles={"Basic controls","Polluted City","Recycling Centre","City Rebuild"};
    static readonly string[] Pictures={"CityGuide","CityGuide","SortGuide","TruckGuide"};
    static readonly string[] Tips={
        "Follow the on-screen prompts near each task.",
        "Use the distances on the left to find your next task.",
        "Sort all 25 items before the two-minute timer expires.",
        "Follow the minimap to each delivery and repair site."
    };
    static readonly string[][] Steps={
        new[]{"W A S D","Walk or drive","Space","Jump on foot","E","Interact or pick up","Mouse","Aim, click or drag","Esc","Pause or leave a task"},
        new[]{"Walk","Collect 25 pieces of waste.","E","Open 3 drains. Drag out debris.","Click","Free 2 dogs by cutting the traps.","E","Take the washer and start a job.","Hold LMB","Spray dirt off 3 streets."},
        new[]{"E / Q","Pick up waste or drop it.","Left click","Aim at a matching bin and throw.","E","Start the belt, clear jams and restart.","Factory","Repair faults and run 4 machines.","R / F","Raise or lower forks. Deliver 4 pallets."},
        new[]{"E","Load 4 packages and enter the truck.","W A S D","Drive to each site. Use E to unload.","01 / 02","Fix benches and deliver shop boxes.","03 / 04","Repair streetlights and windows.","05","Plant trees and hold left click to water."}
    };
    public int Page {get; private set;}
    Texture2D picture;
    GUIStyle label;
    float changed;
    public PlayGuide(int page){Show(page);}
    void Show(int page){
        Page=page;
        picture=Resources.Load<Texture2D>("HowToPlay/"+Pictures[Page]);
        changed=Time.unscaledTime;
    }
    public void Move(int delta){
        int next=Mathf.Clamp(Page+delta,0,Titles.Length-1);
        if(next!=Page)Show(next);
    }
    public bool HandleInput(){
        if(Input.GetKeyDown(KeyCode.LeftArrow))Move(-1);
        if(Input.GetKeyDown(KeyCode.RightArrow))Move(1);
        return Input.GetKeyDown(KeyCode.Escape);
    }
    static void Box(Rect r,Color color,float radius=10){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    void Text(Rect r,string value,int size,Color tint,bool center=false,bool bold=true){
        label??=new GUIStyle(GUI.skin.label){padding=new RectOffset()};
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.fontSize=size;
        label.normal.textColor=tint;
        GUI.Label(r,value,label);
    }
    bool Button(float x,string title,bool primary=false){
        var r=new Rect(x,447,144,48);
        bool hover=r.Contains(Event.current.mousePosition);
        Box(r,hover?Color.white:primary?Mint:Slate);
        Text(r,title,18,hover||primary?Ink:Color.white,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    public bool Draw(){
        GUI.depth=-800;
        var old=GUI.matrix;
        float w=Screen.width,h=Screen.height,s=Mathf.Min(w/1060,h/560);
        Box(new Rect(0,0,w,h),new Color(.01f,.04f,.08f,.84f),0);
        GUI.matrix=Matrix4x4.TRS(new Vector3((w-1020*s)/2,(h-526*s)/2,0),Quaternion.identity,Vector3.one*s);
        Box(new Rect(0,0,1020,526),Ink,20);
        Text(new Rect(34,20,440,26),"TRASHFORM    /    HOW TO PLAY",16,Mint);
        Text(new Rect(840,22,146,30),"0"+(Page+1)+"    /    04",18,Pale,true);
        var color=GUI.color;
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-changed)/.2f);
        GUI.color=new Color(1,1,1,t);
        GUI.BeginGroup(new Rect(34+16*(1-t),51,970,380));
        Text(new Rect(0,0,840,48),(Page==0?"":"0"+Page+"   /   ")+Titles[Page],34,Color.white);
        if(picture)GUI.DrawTexture(new Rect(0,64,490,268),picture,ScaleMode.ScaleToFit);
        Text(new Rect(0,338,520,32),Tips[Page],17,Pale,false,false);
        var steps=Steps[Page];
        for(int i=0;i<steps.Length;i+=2){
            float y=64+i*31;
            var key=new Rect(514,y,94,48);
            Box(key,Slate,8);
            Text(key,steps[i],16,Mint,true);
            Text(new Rect(620,y-3,328,54),steps[i+1],17,Color.white,false,false);
        }
        GUI.EndGroup();
        GUI.color=color;
        Box(new Rect(34,427,952,1),Slate,0);
        bool close=Button(34,"Back");
        for(int i=0;i<4;i++)Box(new Rect(464+i*25,466,14,10),Page==i?Mint:Slate,5);
        if(Page>0 && Button(684,"<  Previous"))Move(-1);
        if(Button(842,Page==3?"Done":"Next  >",true)){
            if(Page==3)close=true;else Move(1);
        }
        GUI.matrix=old;
        return close;
    }
}
