using UnityEngine;

[RequireComponent(typeof(RebuildTruck))]
public sealed class TruckAudio : MonoBehaviour
{
    AudioSource engine, reverse, starter, effects;
    AudioClip door, brake, pickup, load, unload;
    float ignition;
    bool brakeArmed;

    static AudioClip Clip(string id){
        var clip=Resources.Load<AudioClip>("Level3/"+id);
        if(!clip)Debug.LogWarning("Missing Level 3 sound "+id);
        else if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
        return clip;
    }

    AudioSource Channel(string id,float volume,bool loop){
        var source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.loop=loop;
        source.volume=volume;
        if(id!=null)source.clip=Clip(id);
        return source;
    }

    void Awake(){
        engine=Channel("Diesel",0,true);
        reverse=Channel("Reverse",.085f,true);
        starter=Channel("Start",.36f,false);
        effects=Channel(null,1,false);
        door=Clip("Door");
        brake=Clip("Brake");
        pickup=Clip("Pickup");
        load=Clip("Load");
        unload=Clip("Unload");
    }
    void Play(AudioClip clip,float gain){
        if(clip)effects.PlayOneShot(clip,gain);
    }
    public void Pickup()=>Play(pickup,.35f);
    public void LoadCargo()=>Play(load,.53f);
    public void UnloadCargo()=>Play(unload,.44f);

    public void Enter(){
        Play(door,.42f);
        ignition=Time.time;
        if(starter.clip)starter.PlayDelayed(.32f);
        engine.volume=0;
        engine.pitch=.86f;
        if(engine.clip)engine.Play();
    }

    public void Motion(float speed){
        float rate=Mathf.Clamp01(Mathf.Abs(speed)/10f);
        float fade=Mathf.SmoothStep(0,1,(Time.time-ignition-.38f)/.92f);
        engine.volume=Mathf.Lerp(.15f,.27f,rate)*fade;
        engine.pitch=Mathf.Lerp(.86f,1.43f,rate);
        if(speed<-.15f){
            if(!reverse.isPlaying && reverse.clip)reverse.Play();
        }else if(reverse.isPlaying)reverse.Stop();
        if(Mathf.Abs(speed)>3)brakeArmed=true;
        if(brakeArmed && Mathf.Abs(speed)<.65f){
            brakeArmed=false;
            Play(brake,.16f);
        }
    }
    public void Exit(){
        if(brakeArmed)Play(brake,.16f);
        StopMotor();
        Play(door,.38f);
    }
    void StopMotor(){
        brakeArmed=false;
        engine.Stop();reverse.Stop();starter.Stop();
    }
    void OnDisable()=>StopMotor();
}

