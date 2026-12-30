using UnityEngine;

public sealed class MissionAudio : MonoBehaviour
{
    public enum Cue { Pickup, Knock, Fasten, Paper, Swap, Switch, Latch, Power, Shard, Glaze, Brush, Dig, Leaves, Robin, Water, Success }
    static MissionAudio current;
    AudioClip[] clips;
    AudioSource fx, pour, birds;
    float brushTime, nextBird;
    static AudioSource Channel(Transform parent,string id){
        var obj=new GameObject(id);
        obj.transform.SetParent(parent,false);
        var source=obj.AddComponent<AudioSource>();
        source.playOnAwake=false;
        return source;
    }
    void Awake(){
        current=this;
        fx=Channel(transform,"Repair sounds");
        pour=Channel(transform,"Watering can");
        birds=Channel(transform,"Park birds");
        clips=new AudioClip[System.Enum.GetValues(typeof(Cue)).Length];
        foreach(Cue cue in System.Enum.GetValues(typeof(Cue))){
            string path=cue==Cue.Success?"Recycling/Correct":"Level3/"+cue;
            var clip=Resources.Load<AudioClip>(path);
            if(!clip)Debug.LogWarning("Missing mission sound "+path);
            else if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            clips[(int)cue]=clip;
        }
        pour.clip=clips[(int)Cue.Water];
        pour.volume=.24f;pour.loop=true;
        birds.clip=clips[(int)Cue.Robin];
    }

    public static void Play(Cue cue,float gain=.32f){
        if(!current || !current.isActiveAndEnabled)return;
        if(cue==Cue.Brush){
            if(Time.unscaledTime<current.brushTime)return;
            current.brushTime=Time.unscaledTime+.21f;
        }
        var clip=current.clips[(int)cue];
        if(clip)current.fx.PlayOneShot(clip,gain);
    }
    public static void Pour(bool active){
        if(!current)return;
        var source=current.pour;
        if(active && !source.isPlaying && source.clip)source.Play();
        if(!active && source.isPlaying)source.Stop();
    }
    public static void Garden(float progress){
        if(!current || progress<=0)return;
        var source=current.birds;
        source.volume=.055f+.12f*progress;
        if(!source.clip || source.isPlaying || Time.unscaledTime<current.nextBird)return;
        source.Play();
        current.nextBird=Time.unscaledTime+Mathf.Lerp(13,7,progress);
    }
    void OnDisable(){
        if(current==this)current=null;
        if(fx)fx.Stop();
        if(pour)pour.Stop();
        if(birds)birds.Stop();
    }
    void OnEnable()=>current=this;
}
