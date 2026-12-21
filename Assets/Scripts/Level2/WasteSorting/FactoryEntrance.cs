using UnityEngine;

public class FactoryEntrance : MonoBehaviour
{
    public Transform leftDoor, rightDoor;
    public Renderer[] facade;
    public Transform player;
    public CameraFollow follow;
    Vector3 leftClosed, rightClosed, yardOffset;
    WasteSortingManager owner;
    bool cutaway;

    void Start()
    {
        leftClosed = leftDoor.position;
        rightClosed = rightDoor.position;
        yardOffset = follow.offset;
    }

    RecyclingStation[] stations;
    int finished;
    public bool Unlocked => stations != null;
    public int Finished => finished;
    public string Stage(int i) => stations[i].Progress;
    public bool AllDone => finished == 4;

    public void Unlock(WasteSortingManager manager)
    {
        if (owner) return;
        var parts = transform.parent.GetComponentsInChildren<Renderer>();
        stations = new[] {
            new RecyclingStation(parts, "PlasticCrusher", "PlasticBlocks", "Plastic"),
            new RecyclingStation(parts, "PaperShredder", "PaperStack", "Paper"),
            new RecyclingStation(parts, "MetalPress", "MetalBars", "Metal"),
            new RecyclingStation(parts, "GlassCrusher", "GlassPanels", "Glass")
        };
        owner = manager;
        owner.Sounds.Play("Door");
    }

    bool TryStartNearby()
    {
        if (!cutaway || !owner || owner.GameEnded || Time.timeScale <= 0) return false;
        foreach (var station in stations)
            if (station.StartCycle(player.position))
            {
                owner.Sounds.Play(station.MaterialName);
                return true;
            }
        return false;
    }

    void Update()
    {
        if (!owner) return;
        float step = 3f * Time.deltaTime;
        leftDoor.position = Vector3.MoveTowards(leftDoor.position, leftClosed + Vector3.left * 1.95f, step);
        rightDoor.position = Vector3.MoveTowards(rightDoor.position, rightClosed + Vector3.right * 1.95f, step);
        Vector3 delta = player.position - transform.position;
        bool inside = delta.z > (cutaway ? -0.6f : 0f) && Mathf.Abs(player.position.x) < 14f && delta.z < 21.6f;
        if (inside != cutaway)
        {
            cutaway = inside;
            owner.Sounds.Inside = inside;
            foreach (var part in facade) part.enabled = !inside;
        }
        follow.offset = Vector3.Lerp(yardOffset, new Vector3(0, 5.4f, -4.1f),
            Mathf.InverseLerp(-2, 1, delta.z) * (inside || Mathf.Abs(delta.x)<2 ? 1 : 0));
        if (owner.GameEnded) return;
        if (Input.GetKeyDown(KeyCode.E)) TryStartNearby();
        finished = 0;
        foreach (var station in stations)
        {
            station.Tick(Time.deltaTime);
            if (station.Done) finished++;
        }
        if (AllDone) owner.CheckCompletion();
    }

    void OnGUI()
    {
        if (!owner || owner.GameEnded) return;
        string hint = "Enter RECOVERY / 02  -  right of the conveyor";
        if (cutaway)
        {
            hint = "Go to a machine control panel";
            var cam = Camera.main;
            foreach (var station in stations)
            {
                bool near = station.InReach(player.position);
                if (near) hint = station.Running || station.Done ? station.Status : "[E]  Start " + station.Status;
                if (!cam || near) continue;
                Vector3 pt = cam.WorldToScreenPoint(station.Panel + Vector3.up * .8f);
                if (pt.z > 0 && pt.x > 60 && pt.x < Screen.width-60 && pt.y > 90 && pt.y < Screen.height-50)
                    GUI.Box(new Rect(pt.x-60, Screen.height-pt.y-14,120,28),station.Status);
            }
        }
        GUI.Box(new Rect((Screen.width-420)/2, Screen.height-64,420,36),
            $"Machines {finished}/4    |    {hint}");
    }
}
