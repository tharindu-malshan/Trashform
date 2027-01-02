using UnityEngine;

// One local source per player, shared by movement and the sorting interaction.
[DisallowMultipleComponent]
public sealed class PlayerFoley : MonoBehaviour
{
    readonly AudioClip[] steps=new AudioClip[5];
    AudioClip jump, land, pickup, release;
    AudioSource source;
    float distance;
    int nextStep;
    bool jumping;

    public static PlayerFoley For(GameObject player) =>
        player.TryGetComponent<PlayerFoley>(out var existing) ? existing : player.AddComponent<PlayerFoley>();

    void Awake(){
        source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.spatialBlend=0;
        for(int i=0;i<steps.Length;i++)
            steps[i]=Resources.Load<AudioClip>("Player/footstep_concrete_"+i.ToString("000"));
        jump=Resources.Load<AudioClip>("Player/Jump");
        land=Resources.Load<AudioClip>("Player/Land");
        pickup=Resources.Load<AudioClip>("Player/Pickup");
        release=Resources.Load<AudioClip>("Player/Throw");
    }

    void Play(AudioClip clip,float gain){
        if(clip && Time.timeScale>0 && !AudioListener.pause && !LevelLoading.Busy)
            source.PlayOneShot(clip,gain);
    }
    public void PickUp()=>Play(pickup,.55f);
    public void Throw()=>Play(release,.48f);

    public void Moved(Vector3 delta,bool grounded,bool tookOff){
        if(tookOff){
            jumping=true;
            distance=0;
            Play(jump,.38f);
            return;
        }
        if(!grounded)return;
        if(jumping){
            jumping=false;
            distance=0;
            Play(land,.32f);
            return;
        }
        // Measure controller travel, so pushing against a wall cannot produce steps.
        delta.y=0;
        float travel=delta.magnitude;
        if(travel<.15f*Time.deltaTime){distance=0;return;}
        if(distance<=0){
            Play(steps[nextStep],.19f);
            nextStep=(nextStep+1)%steps.Length;
            distance=1.65f;
        }
        distance-=travel;
    }
    public void ResetStride(){distance=0;jumping=false;}
}
