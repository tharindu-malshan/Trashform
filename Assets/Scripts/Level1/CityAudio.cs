using UnityEngine;
using System.Collections.Generic;

public sealed class CityAudio : MonoBehaviour
{
    public static CityAudio Live { get; private set; }
    readonly Dictionary<string,AudioClip> clips = new();
    AudioSource effects, ui, traffic, bubbles, cry;
    float nextCry, nextCity = 4, progress;
    int ambientIndex;
    bool finished;

    AudioSource Channel(string path = null)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        if (path != null) source.clip = clips[path];
        return source;
    }

    void Awake()
    {
        Live = this;
        foreach (var path in new[]{
            "Level1/Traffic","Level1/Crow","Level1/Horn","Level1/Whine","Level1/Bark",
            "Level1/Snip","Level1/Drain","Level1/Bubble","Level3/Leaves","Level3/Robin",
            "Level3/Knock","Level3/Brush","Level3/Switch","Level3/Latch","Level3/Pickup",
            "Recycling/Correct","Recycling/Victory","Menu/Select"})
        {
            clips[path] = Resources.Load<AudioClip>(path);
            if (!clips[path]) Debug.LogWarning("Missing city sound " + path);
        }
        effects = Channel();
        ui = Channel();
        ui.ignoreListenerPause = true;
        traffic = Channel("Level1/Traffic");
        bubbles = Channel("Level1/Bubble");
        cry = Channel("Level1/Whine");
        bubbles.loop = traffic.loop = true;
        bubbles.volume = traffic.volume = 0;
    }

    void OnDestroy(){ if (Live == this) Live = null; }

    public void Play(string path, float volume)
    {
        if (!finished && clips[path]) effects.PlayOneShot(clips[path], volume);
    }

    public void Click() => ui.PlayOneShot(clips["Menu/Select"], .32f);
    public void Success() => Play("Recycling/Correct", .28f);

    public void RestoreProgress(float value)=>progress=value;
    public void Collect(AudioClip pickup, float fraction)
    {
        progress = fraction;
        if (pickup) effects.PlayOneShot(pickup, .55f);
    }

    void Fade(AudioSource source, float target)
    {
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * .55f);
        if (source.volume == 0) { if (source.isPlaying) source.Stop(); }
        else if (!source.isPlaying && source.clip) source.Play();
    }

    public void Drain(float distance)
    {
        if (!finished) Fade(bubbles,.21f * Mathf.Clamp01(1-distance/8));
    }

    public void Dog(float distance)
    {
        if (finished) return;
        cry.volume = .32f * Mathf.Clamp01(1-distance/12);
        if (cry.volume > 0 && Time.time >= nextCry)
        {
            cry.Play();
            nextCry = Time.time + 9;
        }
    }

    public void FreeDog()
    {
        cry.Stop();
        Play("Level1/Bark", .27f);
        StartCoroutine(Paws());
    }

    System.Collections.IEnumerator Paws()
    {
        for (int i=0; i<8; i++)
        {
            Play("Level3/Knock", .085f * (1-i/8f));
            yield return new WaitForSecondsRealtime(i%2==0 ? .09f : .21f);
        }
    }

    void Update()
    {
        if (finished || AudioListener.pause) return;
        Fade(traffic, Time.timeScale > 0 ? Mathf.Lerp(.10f,.045f,progress) : 0);
        if (Time.timeScale <= 0 || Time.time < nextCity) return;
        nextCity = Time.time + 14;
        switch (ambientIndex++ % 3)
        {
            case 0: Play(progress < .5f ? "Level1/Crow" : "Level3/Robin", .12f); break;
            case 1: Play("Level3/Leaves", .11f); break;
            case 2: Play(progress < .75f ? "Level1/Horn" : "Level3/Robin", .065f); break;
        }
    }

    public void Finish()
    {
        finished = true;
        traffic.Stop(); bubbles.Stop(); cry.Stop(); effects.Stop();
        ui.PlayOneShot(clips["Recycling/Victory"], .45f);
    }
}
