using UnityEngine;

public partial class FactoryEntrance : MonoBehaviour
{
    public Transform leftDoor, rightDoor;
    public Renderer[] facade;
    public Transform player;
    public CameraFollow follow;
    Vector3 leftClosed, rightClosed, yardOffset;
    WasteSortingManager owner;
    bool cutaway;
    MachineRepair repair;
    ForkliftDelivery parked;

    void Start()
    {
        leftClosed = leftDoor.position;
        rightClosed = rightDoor.position;
        yardOffset = follow.offset;
        parked = gameObject.AddComponent<ForkliftDelivery>();
        parked.Park(this);
    }

    RecyclingStation[] stations;
    int finished;
    public bool Unlocked => stations != null;
    public int Finished => finished;
    public string Stage(int i) => repair.Status(stations[i]);
    public bool AllDone => finished == 4;
    public ForkliftDelivery Delivery { get; private set; }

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
        repair = gameObject.AddComponent<MachineRepair>();
        repair.Setup(this, stations[Random.Range(0, stations.Length)], owner.Sounds);
        owner.Sounds.Play("Door");CampaignSave.Changed();
    }

    bool TryStartNearby()
    {
        if (!cutaway || !owner || owner.GameEnded || Time.timeScale <= 0) return false;
        if (repair.Interact()) return false;
        foreach (var station in stations)
            if (station.StartCycle(player.position))
            {
                owner.Sounds.Play(station.MaterialName);CampaignSave.Changed();
                return true;
            }
        return false;
    }

    void Update()
    {
        if (!owner) return;
        float step = 3f * Time.deltaTime;
        // Raise the pedestrian door leaf clear of the adjoining freight opening.
        var leftTarget = leftClosed + Vector3.left * 1.95f;
        if (Delivery) leftTarget += Vector3.up * 4.6f;
        leftDoor.position = Vector3.MoveTowards(leftDoor.position, leftTarget, step);
        rightDoor.position = Vector3.MoveTowards(rightDoor.position, rightClosed + Vector3.right * 1.95f, step);
        Vector3 delta = player.position - transform.position;
        bool driving = Delivery && Delivery.Driving;
        bool inside = delta.z > (driving ? -7f : cutaway ? -0.6f : 0f) && Mathf.Abs(player.position.x) < 14f && delta.z < 21.6f;
        if (inside != cutaway)
        {
            cutaway = inside;
            owner.Sounds.Inside = inside;
            foreach (var part in facade) part.enabled = !inside;
        }
        follow.offset = Vector3.Lerp(yardOffset, new Vector3(0, 5.4f, -4.1f),
            Mathf.InverseLerp(-2, 1, delta.z) * (inside || Mathf.Abs(delta.x)<2 ? 1 : 0));
        if (owner.GameEnded || Delivery) return;
        if (Input.GetKeyDown(KeyCode.E)) TryStartNearby();
        if (repair.Open) return;
        finished = 0;
        foreach (var station in stations)
        {
            bool wasDone=station.Done;
            station.Tick(Time.deltaTime);
            if(!wasDone && station.Done)CampaignSave.Changed();
            if (station.Done) finished++;
        }
        if (AllDone)
        {
            Achievements.Award(Badge.FactoryEngineer);
            StartDelivery();
        }
    }

    void StartDelivery(){
            repair.ClearAisle();
            // Keep the wall to the left of the 4 m freight lane, clear only the doorway.
            var wall = transform.parent.Find("Loading bay").GetComponent<BoxCollider>();
            wall.size = new Vector3(12f, wall.size.y, wall.size.z);
            wall.center = new Vector3(-2f, wall.center.y, wall.center.z);
            Delivery = parked;
            Delivery.Begin(owner, stations);
    }

    void OnGUI()
    {
        if (!owner || owner.GameEnded || Delivery) return;
        if (repair.Open || Time.timeScale <= 0) return;
        string hint = "Enter RECOVERY / 02  -  right of the conveyor";
        if (cutaway)
        {
            hint = "Go to a machine control panel";
            var cam = Camera.main;
            foreach (var station in stations)
            {
                bool near = station.InReach(player.position);
                if (near) hint = station.Running || station.Done ? station.Status : "[E]  Start " + station.Status;
                if (!cam || near || repair.Faulted(station)) continue;
                Vector3 pt = cam.WorldToScreenPoint(station.Panel + Vector3.up * .8f);
                if (pt.z > 0 && pt.x > 60 && pt.x < Screen.width-60 && pt.y > 90 && pt.y < Screen.height-50)
                    GUI.Box(new Rect(pt.x-60, Screen.height-pt.y-14,120,28),station.Status);
            }
        }
        if (cutaway) hint = repair.Hint(hint);
        GUI.Box(new Rect((Screen.width-510)/2, Screen.height-64,510,36),
            $"Machines {finished}/4    |    {hint}");
    }
}
