using UnityEngine;

// Follow the hand after PlayerAnimationController has applied the jump pose.
[DefaultExecutionOrder(100)]
public sealed class WastePickup : MonoBehaviour
{
    [Min(0.5f)] public float reach = 2f;
    private readonly Collider[] nearby = new Collider[128];
    private WasteSortingManager manager;
    private Transform hand;
    private BoxCollider candidate;
    private BoxCollider held;
    private Rigidbody body;
    private Vector3 halfSize;
    private string label;
    private bool blocked;
    private GUIStyle style;
    private RecyclingBin[] bins;
    private RecyclingBin target;
    private Camera view;
    private Vector3 start, end;
    private bool throwing;
    private float retryUntil;
    private PlayerAnimationController poses;
    private float pickupTime, aimWeight, windTime, followTime, carryWeight;
    private Vector3 pickupCenter;
    private Quaternion pickupRotation;
    private bool winding;
    private PlayerFoley foley;
    public bool PickingUp => pickupTime > 0f;
    public bool Aiming => held && !throwing && !winding && !PickingUp;

    private void Face(Vector3 point, float dt)
    {
        Vector3 direction = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 720f * dt);
    }

    private void Pose(float crouch, float wind, float swing)
    {
        if (poses) poses.PoseWaste(hand, carryWeight, crouch, aimWeight, wind, swing);
    }


    // Pick the closest projected bin face, including the opening above it.
    private RecyclingBin Aim()
    {
        if (!view) view = Camera.main;
        if (!view || !view.pixelRect.Contains(Input.mousePosition)) return null;
        RecyclingBin best = null;
        float nearest = float.PositiveInfinity;
        foreach (var bin in bins)
        {
            if (!bin || !bin.isActiveAndEnabled) continue;
            Bounds bounds = bin.GetComponent<BoxCollider>().bounds;
            Vector3 top = view.WorldToScreenPoint(bounds.center);
            if (top.z <= 0f) continue;
            Vector3 bottom = view.WorldToScreenPoint(bounds.center - Vector3.up * 2.5f);
            float radius = Mathf.Abs(view.WorldToScreenPoint(bounds.center +
                view.transform.right * (bounds.extents.x + .35f)).x - top.x);
            Vector2 mouse = Input.mousePosition;
            float dx = mouse.x - top.x;
            float dy = mouse.y - Mathf.Clamp(mouse.y, Mathf.Min(bottom.y, top.y), top.y);
            float distance = dx * dx + dy * dy;
            if (distance > radius * radius || distance >= nearest) continue;
            nearest = distance;
            best = bin;
            end = bounds.center;
        }
        return best;
    }

    private static Vector3 Arc(Vector3 from, Vector3 to, float t)
    {
        float lift = Mathf.Max(1.6f, Vector3.Distance(from, to) * .28f);
        return Vector3.Lerp(from, to, t) + Vector3.up * (4f * lift * t * (1f - t));
    }

    private System.Collections.IEnumerator Throw(RecyclingBin bin)
    {
        throwing = true;
        foley.Throw();
        var item = held.GetComponent<WasteItem>();
        item.wrongSortCounted = false;
        float duration = Mathf.Clamp(Vector3.Distance(start, end) / 14f, .55f, 1.25f);
        for (float t = 0; t < 1f; t += Time.deltaTime / duration)
        {
            Place(Arc(start, end, t));
            yield return null;
        }
        Place(end);
        // Keep physics off along the previewed arc, so only the chosen bin scores.
        if (bin && bin.isActiveAndEnabled && Active) bin.Sort(item);
        if (item.isSorted)
        {
            held = null;
            body = null;
            // The conveyor now owns the sorted item.
        }
        else
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                Place(Arc(end, Grip(), t));
                yield return null;
            }
            Place(Grip());
            retryUntil = Time.time + 1.5f;
        }
        throwing = false;
        target = null;
    }

    private Vector3 Grip()
    {
        var grip = hand ? hand.position : transform.TransformPoint(.4f, 1f, .2f);
        return grip + transform.forward * (halfSize.z + .06f);
    }

    private void Awake()
    {
        foley = PlayerFoley.For(gameObject);
        poses = GetComponent<PlayerAnimationController>();
        bins = FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None);
        manager = FindFirstObjectByType<WasteSortingManager>();
        hand = System.Array.Find(GetComponentsInChildren<Transform>(true), t => t.name == "RightHand");
    }

    private bool Active => Time.timeScale > 0f && (!manager || !manager.GameEnded);

    private void LateUpdate()
    {
        if (!Active) return;
        float dt = Time.deltaTime;
        if (throwing)
        {
            followTime = Mathf.Max(0f, followTime - dt);
            carryWeight = Mathf.SmoothStep(0f, 1f, followTime / .32f);
            Pose(0f, 0f, carryWeight);
            return;
        }
        if (!held)
        {
            var nearest = Nearest();
            if (nearest != candidate)
            {
                candidate = nearest;
                if (candidate) label = candidate.name.Replace("(Clone)", "").Replace("_Collectible", "").Replace("Bottle", " Bottle").Replace("SodaCan", "Soda Can").Replace("CardboardBox", "Cardboard Box");
            }
            if (!candidate || !Input.GetKeyDown(KeyCode.E))
            {
                carryWeight = Mathf.MoveTowards(carryWeight, 0f, dt * 6f);
                Pose(0f, 0f, 0f);
                return;
            }
            pickupCenter = candidate.bounds.center;
            pickupRotation = candidate.transform.rotation;
            pickupTime = .68f;
            aimWeight = 0f;
            held = candidate;
            candidate = null;
            body = held.attachedRigidbody;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            held.enabled = false;
            halfSize = Vector3.Scale(held.size, held.transform.lossyScale) * .5f;
            halfSize = new Vector3(Mathf.Abs(halfSize.x), Mathf.Abs(halfSize.y), Mathf.Abs(halfSize.z));
        }

        carryWeight = Mathf.MoveTowards(carryWeight, 1f, dt * 6f);
        if (PickingUp)
        {
            float before = pickupTime;
            pickupTime = Mathf.Max(0f, pickupTime - dt);
            if(before > .39f && pickupTime <= .39f) foley.PickUp();
            float elapsed = .68f - pickupTime;
            Face(pickupCenter, dt);
            float bend = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed / .36f, pickupTime / .32f));
            Pose(bend, 0f, 0f);
            // Keep the item on the ground until the hand reaches down.
            float grip = Mathf.SmoothStep(0f, 1f, (elapsed - .29f) / .15f);
            held.transform.rotation = Quaternion.Slerp(pickupRotation, transform.rotation, grip);
            held.transform.position = Vector3.Lerp(pickupCenter, Grip(), grip)
                - held.transform.TransformVector(held.center);
            return;
        }

        if (!winding)
        {
            target = Aim();
            if (target && Input.GetMouseButtonDown(0))
            {
                winding = true;
                windTime = 0f;
            }
        }
        aimWeight = Mathf.MoveTowards(aimWeight, target ? 1f : 0f, dt * 6f);
        if (target) Face(end, dt);
        if (winding)
        {
            windTime += dt;
            float swing = Mathf.SmoothStep(0f, 1f, (windTime - .21f) / .16f);
            float wind = Mathf.SmoothStep(0f, 1f, windTime / .21f) * (1f - swing);
            Pose(0f, wind, swing);
            Place(Grip());
            if (windTime >= .37f)
            {
                start = Grip();
                winding = false;
                followTime = .32f;
                StartCoroutine(Throw(target));
            }
            return;
        }
        Pose(0f, 0f, 0f);
        start = Grip();
        Place(start);
        var drop = transform.position + Vector3.up * 1.15f + transform.forward * (.8f + halfSize.z);
        blocked = Physics.CheckBox(drop, halfSize, transform.rotation, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        if (!blocked && Input.GetKeyDown(KeyCode.Q))
        {
            Place(drop);
            Release();
        }
    }

    private BoxCollider Nearest()
    {
        var origin = transform.position + Vector3.up * .85f;
        int count = Physics.OverlapSphereNonAlloc(origin, reach, nearby,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = reach * reach;
        BoxCollider result = null;
        for (int i = 0; i < count; i++)
        {
            if (!(nearby[i] is BoxCollider box) || !box.attachedRigidbody ||
                !box.TryGetComponent<WasteItem>(out var item) || item.isSorted) continue;
            float distance = (box.ClosestPoint(origin) - origin).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            result = box;
        }
        return result;
    }

    // Imported meshes have different pivot offsets. Align the fitted box center.
    internal bool IsHolding(WasteItem item)=>held && held.gameObject==item.gameObject;
    internal void RestoreHeld(WasteItem item){
        held=item.GetComponent<BoxCollider>();body=held.attachedRigidbody;
        body.collisionDetectionMode=CollisionDetectionMode.Discrete;
        body.isKinematic=true;held.enabled=false;
        var size=Vector3.Scale(held.size,held.transform.lossyScale)*.5f;
        halfSize=new Vector3(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));
        label=item.name.Replace("(Clone)","");
    }

    private void Place(Vector3 center)
    {
        var root = held.transform;
        root.rotation = transform.rotation;
        root.position = center - root.TransformVector(held.center);
    }

    private void Release()
    {
        if (!held) return;
        held.enabled = true;
        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.WakeUp();
        held = null;
        body = null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        pickupTime = carryWeight = 0f;
        winding = false;
        throwing = false;
        Release();
    }

    private void OnGUI()
    {
        if (!Active || throwing || winding || PickingUp || (!held && !candidate)) return;
        style ??= new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        string action = "[E] Pick up";
        if (held)
        {
            action = target ? "[Left click] Throw to " + target.acceptedWasteType : "Aim at a bin   •   Hold RMB to look";
            if (!blocked) action += "    [Q] Drop";
            if (target && Event.current.type == EventType.Repaint)
            {
                var color = GUI.color;
                GUI.color = new Color(.4f, 1f, .94f);
                for (int i = 1; i <= 22; i++)
                {
                    Vector3 point = view.WorldToScreenPoint(Arc(start, end, i / 22f));
                    if (point.z <= 0) continue;
                    float size = i == 22 ? 12 : 4;
                    GUI.DrawTexture(new Rect(point.x - size/2, Screen.height - point.y - size/2,
                        size, size), Texture2D.whiteTexture);
                }
                GUI.color = color;
            }
            if (Time.time < retryUntil)
                GUI.Box(new Rect(Screen.width/2f - 120, Screen.height - 110, 240, 36), "Wrong bin   -1 life", style);
        }
        float width = Mathf.Min(Screen.width, 520f);
        GUI.Box(new Rect((Screen.width - width) / 2, Screen.height - 68, width, 40),
            action + "   " + label, style);
    }
}
