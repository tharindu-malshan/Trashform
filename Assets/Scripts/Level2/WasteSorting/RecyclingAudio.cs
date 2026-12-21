using UnityEngine;

public sealed class RecyclingAudio : MonoBehaviour
{
    AudioSource effects, yard, factory, belt;
    public bool Inside { get; set; }

    AudioSource Channel(string id, float volume, bool loop = true)
    {
        var source = new GameObject(id).AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.playOnAwake = false;
        source.loop = loop;
        source.volume = volume;
        if (loop) source.clip = Resources.Load<AudioClip>("Recycling/" + id);
        return source;
    }

    void Awake()
    {
        effects = Channel("Recycling effects", 1, false);
        yard = Channel("Yard", .078f);
        factory = Channel("Factory", 0);
        belt = Channel("Belt", .19f);
        yard.Play();
        factory.Play();
    }

    void Update()
    {
        float step = Time.deltaTime * .14f;
        yard.volume = Mathf.MoveTowards(yard.volume, Inside ? 0 : .078f, step);
        factory.volume = Mathf.MoveTowards(factory.volume, Inside ? .075f : 0, step);
    }

    public void Play(string id)
    {
        // Keep continuous and high-frequency effects below the short gameplay cues.
        float volume = id switch
        {
            "Correct" => .34f,
            "Wrong" => .43f,
            "Tick" => .34f,
            "Startup" => .27f,
            "Door" => .24f,
            "Plastic" => .25f,
            "Paper" => .14f,
            "Metal" => .28f,
            "Glass" => .16f,
            "Victory" => .40f,
            _ => .3f
        };
        var clip = Resources.Load<AudioClip>("Recycling/" + id);
        if (clip) effects.PlayOneShot(clip, volume);
    }

    public void StartBelt()
    {
        Play("Startup");
        belt.Play();
    }

    public void StopBelt() => belt.Stop();
}
