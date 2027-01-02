using System.Linq;
using UnityEngine;

// Each station owns one cycle. The combined factory FBX repeats panel and roller names.
internal sealed class RecyclingStation
{
    const float Duration = 5f;
    readonly Transform panel, button, red, green, output;
    readonly Transform[] rotors, rollers, head, rods;
    readonly Vector3 center, buttonHome;
    readonly float side;
    readonly string label;
    float elapsed;
    float stroke;
    bool started;

    public string MaterialName => label;
    public bool Done => elapsed >= Duration;
    internal float Cycle => started?elapsed:-1;
    internal void ResumeCycle(float value){if(value>=0){StartCycle(Panel);Tick(value);}}
    public bool Running => started && !Done;
    public Vector3 Panel => panel.position;
    public Transform Output => output;
    public string Progress => Done ? "Done" : Running ? $"{Mathf.FloorToInt(100 * elapsed / Duration)}%" : "Ready";
    public string Status => Done ? label + "  DONE" : Running ?
        $"{label}  {Mathf.FloorToInt(100 * elapsed / Duration)}%" : label;

    public RecyclingStation(Renderer[] parts, string model, string product, string title)
    {
        label = title;
        Transform[] Find(string prefix) => parts.Where(r => r.name.StartsWith(prefix)).Select(r => r.transform).ToArray();
        center = Find(model + "_Plinth").Single().position;
        side = Mathf.Sign(center.x);
        Transform Nearest(string name) => Find("ControlPanel_" + name)
            .OrderBy(t => (t.position - center).sqrMagnitude).First();
        panel = Nearest("Console");
        button = Nearest("StartButton");
        buttonHome = button.position;
        red = Nearest("RedIndicator");
        green = Nearest("LimeIndicator");
        green.gameObject.SetActive(false);
        rollers = Find("Conveyor_Roller").Where(t => Mathf.Abs(t.position.z-center.z)<1 &&
            Mathf.Abs(t.position.x-center.x)<4.5f).ToArray();
        rotors = parts.Where(r => r.name.StartsWith(model + "_") &&
            (r.name.Contains("_Gear") || r.name.Contains("_Blade") || r.name.Contains("_Drum") ||
             r.name.Contains("_Grinder") || r.name.Contains("_Ring"))).Select(r=>r.transform).ToArray();
        head = Find(model + "_PressHead").Concat(Find(model + "_Caution"))
            .Concat(Find(model + "_Stripe")).Where(t => t.position.y > 2).ToArray();
        rods = Find(model + "_Hydraulic");

        // Reuse one finished bundle from the lower rack as the output template.
        var bundle = parts.Where(r => r.name.StartsWith(product + "_") && r.bounds.center.y < 1.72f).ToArray();
        var bounds = bundle.First().bounds;
        foreach (var part in bundle) bounds.Encapsulate(part.bounds);
        output = new GameObject(title + " recycled batch").transform;
        output.SetParent(panel.parent, true);
        output.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var part in bundle)
        {
            var copy = Object.Instantiate(part.gameObject, part.transform.parent);
            copy.transform.SetParent(output, true);
        }
        output.gameObject.SetActive(false);
    }

    public bool InReach(Vector3 player)
    {
        Vector3 d = Panel - player;
        return d.x*d.x + d.z*d.z <= 4f;
    }

    public void Repaired()
    {
        red.gameObject.SetActive(false);
        green.gameObject.SetActive(true);
    }

    public bool StartCycle(Vector3 player)
    {
        if (started || !InReach(player)) return false;
        started = true;
        red.gameObject.SetActive(false);
        return true;
    }

    public void Tick(float dt)
    {
        if (!Running) return;
        float previous = elapsed;
        elapsed = Mathf.Min(Duration, elapsed + dt);
        float step = elapsed - previous;
        green.gameObject.SetActive(Done || Mathf.Repeat(elapsed, .5f)<.3f);
        button.position = buttonHome + Vector3.forward * (.06f * Mathf.Clamp01(1-elapsed*3));
        foreach (var t in rollers) t.Rotate(Vector3.back, side*step*450, Space.World);
        foreach (var t in rotors)
        {
            Vector3 d = t.position - center;
            Vector3 axis = t.name.Contains("_Gear") ? Vector3.forward * Mathf.Sign(d.x) :
                t.name.Contains("_Blade") || t.name.Contains("_Drum") ?
                Vector3.right * Mathf.Sign(d.y-2.2f) :
                Vector3.up * (Mathf.Abs(d.x)<.4f ? -1 : 1);
            t.Rotate(axis, step*288, Space.World);
        }
        float next = .37f * (1-Mathf.Cos(6*Mathf.PI*Mathf.Min(1,elapsed/3.6f)));
        foreach (var t in head) t.position += Vector3.down * (next-stroke);
        foreach (var t in rods)
        {
            t.position += Vector3.down * ((next-stroke)*.5f);
            var scale = t.localScale;
            int vertical = Mathf.Abs(t.forward.y) > .9f ? 2 : 1;
            scale[vertical] *= (.88f+next)/(.88f+stroke);
            t.localScale = scale;
        }
        stroke = next;
        if (elapsed >= 3)
        {
            output.gameObject.SetActive(true);
            output.position = new Vector3(center.x + side*Mathf.SmoothStep(.8f,3.33f,(elapsed-3)/2),
                center.y + 1.14f, center.z);
        }
    }
}
