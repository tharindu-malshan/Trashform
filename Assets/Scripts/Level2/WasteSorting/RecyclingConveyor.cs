using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class RecyclingConveyor : MonoBehaviour
{
    private const float Speed = 4.5f;
    private Transform door, front, back;
    private Vector3 closed, entry, exit, direction;
    private float length, phase;
    private Transform player, controls;
    private const float UseRadius = 2f;
    private bool running;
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
        if (CanStart && Input.GetKeyDown(KeyCode.E))
        {
            running = true;
            StartCoroutine(ProcessBins());
        }
        if (running) MoveBelt(Speed * Time.deltaTime);
        door.position = Vector3.MoveTowards(door.position, closed + Vector3.up * (atDoor > 0 ? 3.4f : 0f), 6f * Time.deltaTime);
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

    private IEnumerator ProcessBins()
    {
        manager.Sounds.StartBelt();
        var spacing = new WaitForSeconds(.6f);
        foreach (var type in Order)
        {
            var queue = batches[type];
            if (queue.Count == 0) continue;
            currentBatch = type;
            batchSize = queue.Count;
            batchStart = Delivered;
            Debug.Log($"Conveyor {type} started: {batchSize}, previously delivered {Delivered}");
            while (queue.Count > 0)
            {
                StartCoroutine(Transport(queue.Dequeue()));
                if (queue.Count > 0) yield return spacing;
            }
            // Clear the entire line, including the last item in flight.
            while (Delivered < batchStart + batchSize) yield return null;
            Debug.Log($"Conveyor {type} finished: {Delivered} delivered");
            if (Pending > 0) yield return new WaitForSeconds(.8f);
        }
        manager.Sounds.StopBelt();
        running = false;
        manager.CheckCompletion();
    }

    private IEnumerator Transport(BoxCollider box)
    {
        var cargo = box.transform;
        Vector3 origin = cargo.TransformPoint(box.center);
        cargo.gameObject.SetActive(true);
        cargo.rotation = transform.rotation;
        Vector3 offset = Vector3.up * (.5f * Mathf.Abs(box.size.y * cargo.lossyScale.y)) - cargo.TransformVector(box.center);
        for (float t = 0; t < 1; t += Time.deltaTime / .65f)
        {
            cargo.position = Vector3.Lerp(origin, entry, t) + Vector3.up * (6f * t * (1f-t)) + offset;
            yield return null;
        }
        monitor.enabled = true;
        bool opening = false;
        for (float travel = 0; travel < length + .5f; travel += Speed * Time.deltaTime)
        {
            if (!opening && travel >= length - 4.5f) { atDoor++; opening = true; }
            Vector3 point = entry + direction * travel;
            cargo.position = point + offset;
            // Follow the oldest load until it reaches the factory.
            if (!leading) leading = box;
            if (leading == box)
            {
                monitor.transform.position = point - direction * 2.6f + Vector3.up * 2.35f;
                monitor.transform.LookAt(point + Vector3.up * .35f + direction * .5f);
            }
            yield return null;
        }
        if (opening) atDoor--;
        if (leading == box) leading = null;
        Destroy(box.gameObject);
        Pending--;
        Delivered++;
        monitor.enabled = Delivered < batchStart + batchSize;
    }

    private BoxCollider leading;

    private void OnGUI()
    {
        if (!manager || manager.GameEnded) return;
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
