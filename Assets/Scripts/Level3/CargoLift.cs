using UnityEngine;

// Run after the normal walk and jump pose, including when turning with a package.
[DefaultExecutionOrder(150)]
public sealed class CargoLift : MonoBehaviour
{
    enum Stage { Idle, Lift, Carry, Load, Unload }
    Stage stage;
    Transform item,parent;
    PlayerAnimationController pose;
    PlayerMovement movement;
    Vector3 start,finish,offset,initialSize;
    Quaternion initialRotation,face;
    float clock,width;
    bool resume;
    System.Action onPlaced;
    public bool Busy => stage!=Stage.Idle && stage!=Stage.Carry;
    public bool Transferring => stage==Stage.Load || stage==Stage.Unload;
    void Awake(){
        pose=GetComponent<PlayerAnimationController>();
        movement=GetComponent<PlayerMovement>();
    }
    void StartAction(Stage action,Transform pack,Vector3 look){
        stage=action;item=pack;clock=0;
        start=pack.position;initialRotation=pack.rotation;initialSize=pack.lossyScale;
        var delta=look-transform.position;delta.y=0;
        face=delta.sqrMagnitude>.001f ? Quaternion.LookRotation(delta) : transform.rotation;
        resume=movement && movement.enabled;
        if(resume)movement.enabled=false;
    }
    public void Pick(Transform pack){
        StartAction(Stage.Lift,pack,pack.position);
        var meshes=pack.GetComponentsInChildren<Renderer>();
        var bounds=meshes[0].bounds;
        foreach(var r in meshes)bounds.Encapsulate(r.bounds);
        offset=(bounds.center-pack.position)*.64f;
        width=bounds.extents.x*.64f;
    }
    public void Place(Transform pack,Transform destination,Vector3 local,Vector3 look,bool unload,System.Action placed){
        StartAction(unload?Stage.Unload:Stage.Load,pack,look);
        parent=destination;finish=local;onPlaced=placed;
        pack.SetParent(null,true);
        initialSize=pack.localScale;
        if(unload){
            width=.30f;
            offset=Vector3.up*.13f;
        }
    }
    void Resume(){
        if(resume && movement)movement.enabled=true;
        resume=false;
    }
    void OnDisable()=>Resume();
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    void LateUpdate(){
        if(stage==Stage.Idle || !item)return;
        clock+=Time.deltaTime;
        float t=Mathf.Clamp01(clock/(stage==Stage.Unload?1.22f:stage==Stage.Load?1.06f:.88f));
        if(Busy)transform.rotation=Quaternion.Slerp(transform.rotation,face,Ease(0,.32f,t));
        float grip=1,squat=0,lean=5;
        Vector3 hold=new Vector3(0,1.17f,.47f);
        var size=Vector3.one*.64f;
        if(stage==Stage.Lift){
            float reach=Ease(0,.38f,t);
            float rise=Ease(.36f,1,t);
            grip=reach;squat=reach*(1-rise);lean=5*reach+34*squat;
            hold+=new Vector3(0,-.55f,.16f)*squat;
            var target=transform.TransformPoint(hold-offset);
            item.position=Vector3.Lerp(start,target,Ease(.10f,.46f,t));
            item.rotation=Quaternion.Slerp(initialRotation,transform.rotation,reach);
            item.localScale=Vector3.Lerp(initialSize,size,reach);
            if(t>=1){stage=Stage.Carry;Resume();}
        }
        if(stage==Stage.Carry){
            if(item.parent!=transform)item.SetParent(transform,false);
            if(pose && pose.playerAnimator)hold.y+=Mathf.Clamp(pose.playerAnimator.transform.position.y-transform.position.y,-.03f,.03f);
            item.localPosition=hold-offset;
            item.localRotation=Quaternion.identity;
            item.localScale=size;
        }
        if(stage==Stage.Load || stage==Stage.Unload){
            bool unload=stage==Stage.Unload;
            float reach=Ease(0,.44f,t);
            float release=Ease(.56f,.96f,t);
            grip=(unload?Ease(0,.32f,t):1)*(1-release);
            lean=5*grip+12*reach*(1-release);
            hold+=new Vector3(0,.59f,.18f)*reach;
            if(unload)hold.y-=.19f*reach;
            var target=parent.TransformPoint(finish);
            float depart=Ease(.56f,1,t);
            float take=unload?Ease(.08f,.51f,t):1;
            var hands=transform.TransformPoint(hold-offset);
            item.position=Vector3.Lerp(Vector3.Lerp(start,hands,take),target,depart)+Vector3.up*(.52f*4*depart*(1-depart)+.64f*4*take*(1-take));
            item.rotation=Quaternion.Slerp(Quaternion.Slerp(initialRotation,transform.rotation,take),parent.rotation,depart);
            item.localScale=Vector3.Lerp(Vector3.Lerp(initialSize,size,take),parent.lossyScale,depart);
            if(t>=1){
                item.SetParent(parent,false);
                item.localPosition=finish;item.localRotation=Quaternion.identity;item.localScale=Vector3.one;
                item=null;stage=Stage.Idle;Resume();
                var callback=onPlaced;onPlaced=null;callback();
                return;
            }
        }
        if(pose)pose.PoseCargo(transform.TransformPoint(hold),width,grip,squat,lean);
    }
}


