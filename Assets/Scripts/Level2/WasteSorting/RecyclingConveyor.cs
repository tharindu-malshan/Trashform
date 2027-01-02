using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class RecyclingConveyor : MonoBehaviour
{
    private const float Speed = 4.5f;
    private Transform door, front, back;
    private Vector3 closed, entry, exit, direction;
    private float length, phase;
    private Transform player, controls;
    private const float UseRadius = 2f;
    // Running covers the whole delivery session, including the interlock.
    private bool running, jamTriggered;
    private enum Interlock { Clear, Jammed, NeedsRestart }
    private Interlock state;
    private BoxCollider stuck;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Light beacon;
    private AudioSource alarm;
    private float nextAlarm;
    private float LineDelta => state == Interlock.Clear ? Time.deltaTime : 0f;
    private float JamDistance => Vector3.ProjectOnPlane(stuck.transform.TransformPoint(stuck.center) - player.position, Vector3.up).magnitude;
    private const float ClearRadius = 2.6f;
    public bool Running => running;
    private WasteType currentBatch;
    private int batchStart, batchSize;
    private static readonly WasteType[] Order =
        { WasteType.Plastic, WasteType.Paper, WasteType.Metal, WasteType.Glass };
    private readonly Dictionary<WasteType, Queue<BoxCollider>> batches = new();

    private float Distance
    {
        get
        {
            Vector3 delta = controls.position - player.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }

    private bool Ready => !running && !manager.GameEnded && Pending > 0 &&
        manager.sortedWasteItems == manager.totalWasteItems && Pending == manager.totalWasteItems;
    private bool CanStart => Ready && manager.SecondsLeft > 0f && Distance <= UseRadius && Time.timeScale > 0f;
    private readonly Transform[] ribs = new Transform[22];
    private int atDoor;
    private bool freightOpen;
    private Camera monitor;
    private RenderTexture feed;
    private WasteSortingManager manager;
    public int Pending { get; private set; }
    public int Delivered { get; private set; }

    public bool Setup(WasteSortingManager owner)
    {
        manager = owner;
        var surface = transform.Find("Conveyor_RubberBelt");
        var factory = transform.parent.Find("RecyclingFactory");
        door = factory ? factory.Find("RecyclingFactory_MainDoor") : null;
        front = transform.Find("Conveyor_FrontRoller");
        back = transform.Find("Conveyor_BackRoller");
        var rail = transform.Find("Conveyor_LeftRail");
        controls = transform.Find("Conveyor_ControlBox");
        var movement = FindFirstObjectByType<PlayerMovement>();
        if (!surface || !door || !front || !back || !rail || !controls || !movement) return false;
        player = movement.transform;
        foreach (var type in Order) batches.Add(type, new Queue<BoxCollider>());

        // The FBX is centred on its base and runs along the local Z axis.
        closed = door.position;
        var rubber = surface.GetComponent<Renderer>();
        var inlet = transform.parent.TransformPoint(-15f, 0f, 5f);
        entry = new Vector3(inlet.x, rubber.bounds.max.y + .025f, inlet.z);
        exit = new Vector3(closed.x, entry.y, closed.z);
        direction = (exit - entry).normalized;
        length = Vector3.Distance(entry, exit);
        var scale = transform.localScale;
        scale.z *= length / rubber.bounds.size.z;
        transform.localScale = scale;
        transform.rotation = Quaternion.LookRotation(direction);
        transform.position += (entry + exit) * .5f - rubber.bounds.center - Vector3.up * (rubber.bounds.extents.y + .025f);
        // Put the operator station on the accessible side of the inlet.
        foreach (string part in new[] { "Conveyor_ControlBox", "Conveyor_StartButton", "Conveyor_StopButton" })
        {
            Transform panel = transform.Find(part);
            if (panel) panel.RotateAround(transform.position, Vector3.up, 180f);
        }

        for (int i = 0; i < ribs.Length; i++)
        {
            var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rib.name = "Belt tread";
            var col = rib.GetComponent<Collider>();
            col.enabled = false;
            Destroy(col);
            rib.GetComponent<Renderer>().sharedMaterial = rail.GetComponent<Renderer>().sharedMaterial;
            rib.transform.rotation = transform.rotation;
            rib.transform.localScale = new Vector3(3.08f, .032f, .065f);
            rib.transform.SetParent(transform, true);
            ribs[i] = rib.transform;
        }
        var cam = new GameObject("Factory feed");
        cam.transform.SetParent(transform, false);
        monitor = cam.AddComponent<Camera>();
        monitor.enabled = false;
        monitor.fieldOfView = 47;
        monitor.farClipPlane = 60;
        monitor.allowHDR = false;
        feed = new RenderTexture(384, 216, 16);
        monitor.targetTexture = feed;
        MoveBelt(0f);
        enabled = true;
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0 || manager.GameEnded) return;
        if (Input.GetKeyDown(KeyCode.E)) Interact();
        if (state == Interlock.Jammed)
        {
            bool flash = Mathf.Repeat(Time.time, .8f) < .4f;
            beacon.intensity = flash ? 7f : .4f;
            if (Time.time >= nextAlarm)
            {
                alarm.Play();
                nextAlarm = Time.time + 1.6f;
            }
        }
        if (running && state == Interlock.Clear) MoveBelt(Speed * Time.deltaTime);
        float clearance = freightOpen ? 4.8f : atDoor > 0 ? 3.4f : 0f;
        door.position = Vector3.MoveTowards(door.position, closed + Vector3.up * clearance, 6f * LineDelta);
    }

    private void Interact()
    {
        if (Time.timeScale <= 0 || manager.GameEnded) return;
        if (state == Interlock.Jammed)
        {
            if (JamDistance > ClearRadius) return;
            // Lift the wedged load off the rail and return it to its original slot.
            stuck.transform.SetPositionAndRotation(originalPosition, originalRotation);
            stuck = null;
            alarm.Stop();
            beacon.enabled = false;
            manager.Sounds.Play("Correct");
            state = Interlock.NeedsRestart;CampaignSave.Changed();
        }
        else if (state == Interlock.NeedsRestart)
        {
            if (Distance > UseRadius) return;
            state = Interlock.Clear;CampaignSave.Changed();
            manager.Sounds.StartBelt();
        }
        else if (CanStart)
        {
            running = true;CampaignSave.Changed();
            StartCoroutine(ProcessBins());
        }
    }

    private void Jam(BoxCollider box)
    {
        jamTriggered = true;CampaignSave.Changed();
        state = Interlock.Jammed;
        stuck = box;
        originalPosition = box.transform.position;
        originalRotation = box.transform.rotation;
        var side = Vector3.Dot(controls.position - entry, transform.right) > 0 ? transform.right : -transform.right;
        box.transform.position += side * 1.18f + Vector3.up * .16f;
        box.transform.RotateAround(box.transform.TransformPoint(box.center), direction, 38f);
        manager.Sounds.StopBelt();
        var warning = new GameObject("Conveyor jam warning");
        warning.transform.SetParent(transform, false);
        warning.transform.position = box.transform.TransformPoint(box.center) + Vector3.up * .65f;
        beacon = warning.AddComponent<Light>();
        beacon.color = Color.red;
        beacon.range = 4f;
        alarm = warning.AddComponent<AudioSource>();
        alarm.playOnAwake = false;
        alarm.clip = Resources.Load<AudioClip>("Recycling/JamAlarm");
        alarm.volume = .18f;
        nextAlarm = Time.time;
    }

    private IEnumerator WaitForLine(float seconds)
    {
        while (seconds > 0f || state != Interlock.Clear)
        {
            yield return null;
            seconds -= LineDelta;
        }
    }

    private void MoveBelt(float step)
    {
        phase = Mathf.Repeat(phase + step, length);
        for (int i = 0; i < ribs.Length; i++)
            ribs[i].position = entry + direction * Mathf.Repeat(phase + length * i / ribs.Length, length) - Vector3.up * .016f;
        float degrees = step / .24f * Mathf.Rad2Deg;
        front.Rotate(transform.right, degrees, Space.World);
        back.Rotate(transform.right, degrees, Space.World);
    }

    public void Store(WasteItem item, RecyclingBin bin)
    {
        var box = item.GetComponent<BoxCollider>();
        box.enabled = false;
        var body = item.GetComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
        // Keep the actual item inside its bin until the operator starts the line.
        item.transform.position = bin.GetComponent<Collider>().bounds.center - item.transform.TransformVector(box.center);
        item.gameObject.SetActive(false);
        batches[bin.acceptedWasteType].Enqueue(box);
        Pending++;
    }

    private IEnumerator ProcessBins(float[] saved=null, int lockState=0)
    {
        manager.Sounds.StartBelt();

        foreach (var type in Order)
        {
            var queue = batches[type];
            if (queue.Count == 0) continue;
            currentBatch = type;
            batchSize = queue.Count;
            batchStart = Delivered;
            Debug.Log($"Conveyor {type} started: {batchSize}, previously delivered {Delivered}");
            if(saved!=null && saved.Length>0){
                foreach(float distance in saved)StartCoroutine(Transport(queue.Dequeue(),distance));
                if(lockState==(int)Interlock.Jammed)Jam(leading);
                if(lockState==(int)Interlock.NeedsRestart){state=Interlock.NeedsRestart;manager.Sounds.StopBelt();}
                saved=null;
                if(queue.Count>0)yield return WaitForLine(.6f);
            }
            while (queue.Count > 0)
            {
                StartCoroutine(Transport(queue.Dequeue()));
                if (queue.Count > 0) yield return WaitForLine(.6f);
            }
            // Clear the entire line, including the last item in flight.
            while (Delivered < batchStart + batchSize) yield return null;
            Debug.Log($"Conveyor {type} finished: {Delivered} delivered");
            if (Pending > 0) yield return WaitForLine(.8f);
        }
        manager.Sounds.StopBelt();
        running = false;
        manager.CheckCompletion();
    }

    private IEnumerator Transport(BoxCollider box,float start=-1)
    {
        var cargo = box.transform;
        var flight=new Flight();moving.Add(flight);
        Vector3 origin = cargo.TransformPoint(box.center);
        cargo.gameObject.SetActive(true);
        cargo.rotation = transform.rotation;
        Vector3 offset = Vector3.up * (.5f * Mathf.Abs(box.size.y * cargo.lossyScale.y)) - cargo.TransformVector(box.center);
        for (float t = start<0 ? 1+start : 1; t < 1; t += LineDelta / .65f)
        {
            flight.distance=t-1;
            cargo.position = Vector3.Lerp(origin, entry, t) + Vector3.up * (6f * t * (1f-t)) + offset;
            yield return null;
        }
        monitor.enabled = true;
        bool opening = false;
        for (float travel = Mathf.Max(0,start); travel < length + .5f; travel += Speed * LineDelta)
        {
            if (state != Interlock.Clear) { yield return null; continue; }
            if (!opening && travel >= length - 4.5f) { atDoor++; opening = true; }
            flight.distance=travel;
            Vector3 point = entry + direction * travel;
            cargo.position = point + offset;
            // Follow the oldest load until it reaches the factory.
            if (!leading) leading = box;
            if (leading == box)
            {
                if (!jamTriggered && travel >= length * .42f) Jam(box);
                monitor.transform.position = point - direction * 2.6f + Vector3.up * 2.35f;
                monitor.transform.LookAt(stuck ? stuck.transform.TransformPoint(stuck.center) : point + Vector3.up * .35f + direction * .5f);
            }
            yield return null;
        }
        if (opening) atDoor--;
        if (leading == box) leading = null;
        Destroy(box.gameObject);
        Pending--;
        moving.Remove(flight);Delivered++;CampaignSave.Changed();
        monitor.enabled = Delivered < batchStart + batchSize;
    }

    private BoxCollider leading;

    // Leave the inlet anchored in the yard and clear the forklift turning lane.
    public IEnumerator Retract()
    {
        freightOpen = true;
        var originalScale = transform.localScale;
        var originalPosition = transform.position;
        float elapsed = 0;
        while (elapsed < 1.25f)
        {
            elapsed += Time.deltaTime;
            float fraction = Mathf.SmoothStep(0, .45f, elapsed / 1.25f);
            var scale = originalScale;
            scale.z *= 1 - fraction;
            transform.localScale = scale;
            transform.position = originalPosition - direction * (length * fraction * .5f);
            yield return null;
        }
    }

    private void OnGUI()
    {
        if (!manager || manager.GameEnded) return;
        if (state != Interlock.Clear)
        {
            if (Time.timeScale <= 0) return;
            bool jam = state == Interlock.Jammed;
            float distance = jam ? JamDistance : Distance;
            string prompt = jam
                ? (distance <= ClearRadius ? "[E]  Free the trapped item" : $"Go to the trapped item   {distance:0.0} m")
                : (distance <= UseRadius ? "[E]  Restart conveyor" : $"Return to the control box   {distance:0.0} m");
            var target = jam ? beacon.transform.position : controls.position + Vector3.up * .9f;
            var tint = jam ? new Color(1f,.32f,.23f) : new Color(.32f,1f,.76f);
            var panel = new Rect(Screen.width * .5f - 155, Screen.height - 96, 310, 64);
            Color previous = GUI.color;
            GUI.color = new Color(.025f,.075f,.12f,.97f);
            GUI.DrawTexture(panel,Texture2D.whiteTexture);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(panel.x,panel.y,panel.width,3),Texture2D.whiteTexture);
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 15 };
            label.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x,panel.y+5,310,26),jam ? "CONVEYOR JAM" : "JAM CLEARED",label);
            var view = Camera.main;
            if (view)
            {
                var pos = view.WorldToScreenPoint(target);
                float x = Mathf.Clamp(pos.x,75,Screen.width-75);
                float y = Mathf.Clamp(Screen.height-pos.y,40,Screen.height-135);
                GUI.Box(new Rect(x-70,y-14,140,28),jam ? "JAMMED ITEM" : "CONTROL BOX");
            }
            GUI.color = Color.white;
            label.fontSize = 14;
            GUI.Label(new Rect(panel.x,panel.y+30,310,28),prompt,label);
            GUI.color = previous;
        }
        if (Ready)
        {
            float width = Mathf.Min(380, Screen.width);
            string hint = CanStart ? "[E]  Start recycling" :
                $"All sorted!   Go to conveyor controls   {Distance:0.0} m";
            GUI.Box(new Rect((Screen.width - width) / 2, Screen.height - 64, width, 36), hint);
            var view = Camera.main;
            if (view)
            {
                Vector3 point = view.WorldToScreenPoint(controls.position + Vector3.up * .9f);
                float x = Mathf.Clamp(point.x, 70, Screen.width - 70);
                float y = Mathf.Clamp(Screen.height - point.y, 32, Screen.height - 95);
                GUI.Box(new Rect(x - 64, y - 12, 128, 24), "CONTROL BOX");
            }
            return;
        }
        if (!running || !monitor || !monitor.enabled || !feed.IsCreated()) return;
        float w = Mathf.Min(320f, Screen.width * .26f);
        float h = w * 9 / 16;
        var rect = new Rect(Screen.width - w - 14, Screen.height - h - 16, w, h);
        GUI.DrawTexture(rect, feed);
        GUI.Box(new Rect(rect.x, rect.y - 24, w, 24), $"{currentBatch}  {Delivered - batchStart}/{batchSize}   |   Total  {Delivered}/{manager.totalWasteItems}");
    }

    private void OnDestroy()
    {
        if (monitor) monitor.targetTexture = null;
        if (feed) Destroy(feed);
    }
}
