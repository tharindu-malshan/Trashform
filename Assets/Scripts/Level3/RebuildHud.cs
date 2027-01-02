using UnityEngine;

static class RebuildHud
{
    static readonly Color Ink=new Color32(6,27,43,246), Mint=new Color32(87,239,186,255),
        Pale=new Color32(189,218,230,255), Track=new Color32(46,74,87,255);
    static readonly string[] Names={"City logistics","Restore the park","Pack & deliver","Bus station","North apartments","Green the city"};
    static readonly string[] Results={"","Park restored","Shops reopened","Station restored","Windows repaired","City in bloom"};
    static GUIStyle style;

    static void Fill(float x,float y,float w,float h,Color c,float radius=0){
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    static void Label(float x,float y,float w,float h,string value,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft){
        style ??= new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,padding=new RectOffset()};
        style.fontSize=size;style.alignment=align;style.normal.textColor=c;
        GUI.Label(new Rect(x,y,w,h),value,style);
    }
    static void Panel(float w,float h){
        Fill(0,4,w,h,new Color(0,0,0,.24f),14);
        Fill(0,0,w,h,Ink,14);
    }
    static void Bars(float x,float y,float w,int count,float progress){
        float span=(w+5)/count;
        for(int i=0;i<count;i++){
            Fill(x+i*span,y,span-5,6,Track,3);
            float amount=Mathf.Clamp01(progress-i);
            if(amount>0)Fill(x+i*span,y,(span-5)*amount,6,Mint,3);
        }
    }
    public static void Card(int id,int done,int count,string detail){
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.matrix;
        float s=Mathf.Min(1,Screen.width/810f,Screen.height/510f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(16,16,0),Quaternion.identity,Vector3.one*s);
        Panel(324,132);
        Fill(17,16,42,42,Mint,11);
        Label(17,16,42,42,"0"+id,21,Ink,TextAnchor.MiddleCenter);
        Label(72,13,230,19,"LEVEL 03    /    MISSION "+id+" OF 5",12,Mint);
        Label(72,31,235,30,Names[id],21,Color.white);
        Fill(18,70,288,1,Track);
        Label(18,76,242,29,detail,14,Pale);
        Label(255,76,51,29,done+" / "+count,15,Mint,TextAnchor.MiddleRight);
        Bars(18,111,288,count,done);
        GUI.matrix=old;
    }
    public static void Freight(bool driving,int done,string detail,string[] rows,string[] status,Color[] colors){
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.matrix;
        float s=Mathf.Min(1,Screen.width/900f,Screen.height/540f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(16,16,0),Quaternion.identity,Vector3.one*s);
        Panel(302,214);
        Label(18,12,240,20,"LEVEL 03    /    CITY LOGISTICS",12,Mint);
        Label(18,31,220,30,driving?"Delivery sites":"Load the truck",21,Color.white);
        Label(230,31,54,30,done+" / 4",16,Mint,TextAnchor.MiddleRight);
        Bars(18,68,266,4,done);
        for(int i=0;i<4;i++){
            int y=81+i*24;
            Fill(18,y+7,10,10,colors[i],4);
            Label(39,y,183,24,rows[i],15,Color.white);
            Label(222,y,62,24,status[i],14,Pale,TextAnchor.MiddleRight);
        }
        Label(18,178,266,26,detail,14,Mint);
        GUI.matrix=old;
    }
    static void Rotate(float angle,Vector2 pivot){
        GUI.matrix=GUI.matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,angle),Vector3.one)
            *Matrix4x4.Translate(-pivot);
    }
    static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    public static void Win(int id,float age,float duration){
        if(age<0 || age>=duration || Event.current.type!=EventType.Repaint)return;
        if(id<5 && (OpeningCinematic.Playing || Object.FindAnyObjectByType<CityFinale>()))return;
        var old=GUI.matrix;
        var tint=GUI.color;
        float alpha=Ease(age/.26f)*Ease((duration-age)/.32f);
        float scale=Mathf.Min(1,Screen.width/520f,Screen.height/460f);
        GUI.color=new Color(1,1,1,alpha);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f-203*scale,Screen.height*.12f-48*(1-alpha),0),Quaternion.identity,Vector3.one*scale);
        Panel(406,128);
        float burst=Ease((age-.12f)/.6f);
        var baseMatrix=GUI.matrix;
        for(int i=0;i<18 && burst<1;i++){
            float a=i*2.4f;
            var p=new Vector2(203+Mathf.Cos(a)*(209+burst*55),64+Mathf.Sin(a)*(69+burst*26));
            Rotate(i*32+burst*90,p);
            Fill(p.x,p.y,5*(1-burst),11*(1-burst),i%2==0?Mint:new Color(1,.8f,.33f));
            GUI.matrix=baseMatrix;
        }
        Fill(22,25,58,58,Mint,29);
        Rotate(45,new Vector2(36,53));
        Fill(36,50,16*Ease((age-.15f)/.13f),6,Ink,3);
        GUI.matrix=baseMatrix;
        Rotate(-45,new Vector2(46,64));
        Fill(46,61,29*Ease((age-.28f)/.21f),6,Ink,3);
        GUI.matrix=baseMatrix;
        Label(98,14,299,23,"MISSION 0"+id+"    /    COMPLETE",13,Mint);
        Label(98,34,299,34,Results[id],26,Color.white);
        Label(98,68,299,22,id==5?"All five missions complete":"Next up    /    "+Names[id+1],15,Pale);
        Bars(23,104,360,5,id-1+Ease((age-.32f)/.58f));
        GUI.color=tint;GUI.matrix=old;
    }
}
