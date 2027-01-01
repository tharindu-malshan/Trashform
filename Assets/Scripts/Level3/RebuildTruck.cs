using UnityEngine;
using System.Linq;

[RequireComponent(typeof(BoxCollider))]
public sealed partial class RebuildTruck : MonoBehaviour
{
    public Transform model;
    public CharacterController driver;
    public CameraFollow follow;
    public bool Driving { get; private set; }
    CargoMission cargo;
    public TruckAudio Sounds { get; private set; }
    BoxCollider body;
    Transform[] wheels;
    Vector3 normalView;
    float speed, side, warning;
    readonly Collider[] contacts = new Collider[48];

    void Start()
    {
        cargo = GetComponent<CargoMission>();
        Sounds = gameObject.AddComponent<TruckAudio>();
        body = GetComponent<BoxCollider>();
        model.SetParent(transform, true);
        wheels = model.GetComponentsInChildren<Transform>()
            .Where(t => t.name.StartsWith("RecyclingTruck_Wheel")).ToArray();
        normalView = follow.offset;
    }

    bool Nearby => driver.isGrounded && Vector3.Distance(body.ClosestPoint(driver.bounds.center), driver.bounds.center) < 2f;

    void Update()
    {
        if (Time.timeScale <= 0) return;
        if (Input.GetKeyDown(KeyCode.E)) Interact();
        if (Driving) Drive(Input.GetAxisRaw("Vertical"), Input.GetAxisRaw("Horizontal"), Time.deltaTime);
    }

    public void Interact()
    {
        if (!Driving)
        {
            if (cargo && cargo.HandleUse()) return;
            if (!Nearby) return;
            Mount();
            return;
        }
        ExitTruck();
    }

    internal void Mount(){
            side = transform.InverseTransformPoint(driver.transform.position).x < 0 ? -1 : 1;
            driver.gameObject.SetActive(false);
            driver.transform.position = transform.position;
            follow.target = transform;
            follow.offset = new Vector3(0,10,-8);
            Driving = true;
            Sounds.Enter();
    }

    void ExitTruck(){
        speed = 0;
        foreach (float z in new[]{1.85f,0,-2f})
        foreach (float sign in new[]{side,-side})
        {
            Vector3 p = transform.TransformPoint(sign * (body.size.x/2 + driver.radius + .35f),0,z);
            if (!Physics.Raycast(p, Vector3.down, out var hit, 3, ~0, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(hit.point.y - body.bounds.min.y) > .32f) continue;
            p = hit.point + Vector3.up * .1f;
            Vector3 bottom = p + Vector3.up * driver.radius;
            Vector3 top = p + Vector3.up * (driver.height - driver.radius);
            if (Physics.CheckCapsule(bottom,top,driver.radius,~0,QueryTriggerInteraction.Ignore)) continue;
            driver.transform.position = p;
            driver.gameObject.SetActive(true);
            follow.target = driver.transform;
            follow.offset = normalView;
            Driving = false;
            Sounds.Exit();
            return;
        }
        warning = Time.time + 2;
    }

    // Substep steering and movement together to check all four corners before moving.
    public void Drive(float throttle, float steer, float dt)
    {
        if (!Driving || dt <= 0) return;
        speed = Mathf.MoveTowards(speed, throttle * (throttle < 0 ? 5 : 10),
            dt * (throttle == 0 ? 9 : throttle * speed < 0 ? 14 : 5));
        int steps = Mathf.CeilToInt(Mathf.Abs(speed * dt) / .065f);
        for (int i = 0; i < steps; i++)
        {
            float distance = speed * dt / steps;
            var rot = transform.rotation * Quaternion.Euler(0,steer * distance * 10f,0);
            Vector3 p = transform.position + rot * Vector3.forward * distance;
            Vector3 half = body.size * .5f;
            // Clearance for raised paving and painted lane markings.
            int count = Physics.OverlapBoxNonAlloc(p + Vector3.up * .16f,
                half - Vector3.up * .16f, contacts,rot,~0,QueryTriggerInteraction.Ignore);
            for (int j=0;j<count;j++)
                if (contacts[j] != body) { speed = 0; return; }
            if (!Physics.Raycast(p, Vector3.down, out var ground, 3, ~0, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(ground.point.y - (p.y-half.y)) > .28f) { speed=0; return; }
            p.y = Mathf.MoveTowards(p.y,ground.point.y+half.y,.02f);
            transform.SetPositionAndRotation(p,rot);
            // Keep the existing building visibility checks focused on the vehicle.
            driver.transform.position = p;
            foreach(var wheel in wheels) wheel.Rotate(transform.right,distance/.53f*Mathf.Rad2Deg,Space.World);
        }
    }

    void LateUpdate()
    {
        if (Driving) Sounds.Motion(speed);
    }

    void OnGUI()
    {
        if (!Driving && (!Nearby || (cargo && (!cargo.CanDrive || cargo.Unloading || cargo.Busy)))) return;
        string hint = !Driving ? "[E]  Enter truck" : Time.time < warning ?
            "Exit blocked - move to an open spot" :
            $"W/S  Drive     A/D  Steer     E  Exit     {Mathf.RoundToInt(Mathf.Abs(speed)*3.6f)} km/h";
        float width = Driving ? 390 : 180;
        GUI.Box(new Rect((Screen.width-width)/2,Screen.height-63,width,36),hint);
    }
}

