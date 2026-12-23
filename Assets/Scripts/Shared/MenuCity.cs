using UnityEngine;

// All set dressing belongs to the title screen and is removed before the film.
public sealed class MenuCity : MonoBehaviour
{
    Camera cam;
    CameraFollow follow;
    Animator actor;
    AnimatorUpdateMode mode;
    Vector3 position, origin;
    Quaternion rotation;
    Color sky, haze, sunlight;
    float fov, density, intensity;
    bool fog;
    Texture2D wisp;
    Sprite cloud;
    PlayerAnimationController pose;
    CameraClearFlags clear;
    Light sun;
    Transform litter;
    Vector3[] sizes;
    readonly Transform[] trees = new Transform[14], flock = new Transform[7], smoke = new Transform[13];
    readonly Material[] paints = new Material[5];

    void Awake()
    {
        cam=Camera.main;
        position=cam.transform.position; rotation=cam.transform.rotation;
        fov=cam.fieldOfView; sky=cam.backgroundColor; clear=cam.clearFlags;
        cam.clearFlags=CameraClearFlags.SolidColor;
        follow=cam.GetComponent<CameraFollow>();
        follow.enabled=false;
        origin=follow.target.position;
        actor=follow.target.GetComponentInChildren<Animator>();
        pose=follow.target.GetComponent<PlayerAnimationController>();
        if(pose)pose.MenuIdle=true;
        if(actor){mode=actor.updateMode; actor.updateMode=AnimatorUpdateMode.UnscaledTime;}
        litter=GameObject.Find("WasteObjects")?.transform;
        if(litter){sizes=new Vector3[litter.childCount];for(int i=0;i<sizes.Length;i++)sizes[i]=litter.GetChild(i).localScale;}
        sun=RenderSettings.sun;
        if(!sun) sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
        if(sun){intensity=sun.intensity; sunlight=sun.color;}
        fog=RenderSettings.fog; haze=RenderSettings.fogColor;
        density=RenderSettings.fogDensity;
        RenderSettings.fog=true;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        string[] swatches={"604B38","218667","76BC50","44A864","243644"};
        for(int i=0;i<paints.Length;i++){
            ColorUtility.TryParseHtmlString("#"+swatches[i],out var color);
            paints[i]=new Material(shader){color=color};
            paints[i].SetFloat("_Smoothness",.05f);
        }
        for(int i=0;i<trees.Length;i++){
            float side=i%2==0?1:-1;
            var t=trees[i]=Group("Street tree",new Vector3(side*5.6f,0,6+5*(i/2)));
            Part(t,0,new Vector3(0,1.5f,0),new Vector3(.24f,3,.24f));
            for(int j=0;j<4;j++)Part(t,1+j%3,new Vector3(Mathf.Sin(j*2)*.76f,3.1f+j*.38f,
                Mathf.Cos(j*2)*.65f),new Vector3(2.3f,2.3f+.5f*Mathf.Sin(i+j),2),true);
        }
        for(int i=0;i<flock.Length;i++){
            var b=flock[i]=Group("Swallow",Vector3.zero);
            for(int j=-1;j<=1;j+=2)Part(b,4,new Vector3(j*.24f,0,0),new Vector3(.55f,.06f,.16f));
        }
        wisp=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            float d=Vector2.Distance(new Vector2(x,y),Vector2.one*31.5f)/32;
            wisp.SetPixel(x,y,new Color(.26f,.22f,.19f,.5f*Mathf.SmoothStep(1,0,d)));
        }
        wisp.Apply();cloud=Sprite.Create(wisp,new Rect(0,0,64,64),Vector2.one*.5f,64);
        for(int i=0;i<smoke.Length;i++){
            smoke[i]=Group("Haze",Vector3.zero);
            smoke[i].gameObject.AddComponent<SpriteRenderer>().sprite=cloud;
        }
    }

    Transform Group(string id,Vector3 point){
        var t=new GameObject(id).transform;t.SetParent(transform,false);t.localPosition=point;return t;
    }

    Transform Part(Transform parent,int color,Vector3 p,Vector3 size,bool round=false){
        var o=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
        o.GetComponent<Collider>().enabled=false;
        o.GetComponent<Renderer>().sharedMaterial=paints[color];
        o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;
        return o.transform;
    }

    void LateUpdate(){
        float t=Time.unscaledTime;
        float clean=Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(.265f*t-.45f));
        cam.fieldOfView=48;
        cam.transform.position=origin+new Vector3(-.85f+.38f*Mathf.Sin(t*.18f),1.58f+.12f*Mathf.Cos(.27f*t),-4.15f);
        cam.transform.LookAt(origin+new Vector3(-1.42f,1.1f,1.1f));
        cam.backgroundColor=RenderSettings.fogColor=Color.Lerp(new Color(.64f,.54f,.43f),new Color(.52f,.84f,.98f),clean);
        RenderSettings.fogDensity=Mathf.Lerp(.043f,.012f,clean);
        if(sun){sun.color=Color.Lerp(new Color(1,.78f,.56f),new Color(1,.98f,.9f),clean);sun.intensity=Mathf.Lerp(1.1f,2.1f,clean);}
        if(litter)for(int i=0;i<sizes.Length;i++)litter.GetChild(i).localScale=sizes[i]*(1-clean);
        foreach(var tree in trees){
            tree.localScale=Vector3.one*Mathf.SmoothStep(.03f,1,clean);
            tree.localRotation=Quaternion.Euler(0,0,2.5f*Mathf.Sin(t*1.6f+tree.position.z));
        }
        for(int i=0;i<flock.Length;i++){
            var b=flock[i];b.localPosition=new Vector3(Mathf.Repeat(3*t,36)-19+i*1.25f,8+Mathf.Sin(i*2),24+i);
            b.localScale=Vector3.one*clean;
            for(int j=0;j<2;j++)b.GetChild(j).localRotation=Quaternion.Euler(0,0,(j*2-1)*32*Mathf.Sin(t*7+i));
        }
        for(int i=0;i<smoke.Length;i++){
            float a=Mathf.Repeat(t*.11f+i*.077f,1);
            smoke[i].localPosition=new Vector3(3-a*7,1+11*a,19+Mathf.Sin(i*2));
            smoke[i].localScale=Vector3.one*((1-clean)*Mathf.Sin(a*Mathf.PI)*(5+6*a));
        }
    }

    public void Restore(){
        enabled=false;
        if(litter)for(int i=0;i<sizes.Length;i++)litter.GetChild(i).localScale=sizes[i];
        cam.transform.SetPositionAndRotation(position,rotation);cam.fieldOfView=fov;
        cam.backgroundColor=sky;cam.clearFlags=clear;follow.enabled=true;
        if(actor)actor.updateMode=mode;
        if(pose)pose.MenuIdle=false;
        Destroy(cloud);Destroy(wisp);
        RenderSettings.fog=fog;RenderSettings.fogColor=haze;
        RenderSettings.fogDensity=density;
        if(sun){sun.color=sunlight;sun.intensity=intensity;}
        foreach(var paint in paints)Destroy(paint);
        Destroy(gameObject);
    }
}
