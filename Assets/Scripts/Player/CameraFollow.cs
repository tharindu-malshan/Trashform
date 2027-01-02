using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public bool ForkliftView { get; set; }
    public Vector3 offset = new Vector3(0, 7, -10);
    public float smoothSpeed = 5f;
    public const string SensitivityKey = "TF.CameraSensitivity";

    readonly RaycastHit[] hits = new RaycastHit[48];
    Camera view;
    Transform previous;
    WastePickup pickup;
    ParkRestoration park;
    CargoMission cargo;
    float cargoSide;
    float yaw, tilt, zoom = 1f, distance, sensitivity;
    Quaternion orbit;
    float extraPitch;
    bool captured;

    void Awake()
    {
        view = GetComponent<Camera>();
    }

    void OnEnable()
    {
        sensitivity = PlayerPrefs.GetInt(SensitivityKey, 100) * .025f;
        previous = null;
    }

    void OnDisable() => Capture(false);
    void OnApplicationFocus(bool focus) { if (!focus) Capture(false); }

    void Capture(bool value)
    {
        if (captured == value && (!value || Cursor.lockState == CursorLockMode.Locked)) return;
        captured = value;
        Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !value;
    }

    void Look(float x, float y, float wheel)
    {
        yaw = Mathf.Repeat(yaw + x * sensitivity, 360f);
        tilt = Mathf.Clamp(tilt - y * sensitivity, -65f, 60f);
        zoom = Mathf.Clamp(zoom - wheel * .09f, .32f, 1.45f);
    }

    float Clearance(Vector3 pivot, Vector3 back, float length)
    {
        // Enclose the near plane, including its corners on wide screens.
        float h = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
        float radius = view.nearClipPlane * Mathf.Sqrt(1 + h*h*(1 + view.aspect*view.aspect)) + .06f;
        int count = Physics.SphereCastNonAlloc(pivot, radius, back, hits, length,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider.transform.IsChildOf(target) || hit.collider.attachedRigidbody) continue;
            // A sweep starting against the floor or wall may return a zero
            // distance even when the camera is travelling away from it.
            if (hit.distance <= .001f && hit.collider is BoxCollider)
            {
                var normal = pivot - hit.collider.ClosestPoint(pivot);
                if (Vector3.Dot(normal, back) > 0f) continue;
            }
            length = Mathf.Min(length, Mathf.Max(.08f, hit.distance - .04f));
        }
        return length;
    }

    // In the narrow loading lane a normal collision zoom can put the camera
    // inside the helmet. Check both directions along the rear bumper instead.
    void FrameCargo(Vector3 pivot, ref Quaternion wanted, ref float length)
    {
        if (!cargo || !cargo.NearTailgate) { cargoSide = 0; return; }
        float truckYaw = cargo.transform.eulerAngles.y;
        bool placing = cargo.Transferring;
        float requested = Clearance(pivot, wanted * Vector3.back, 5f);
        if (!placing && requested >= 3.2f) { cargoSide = 0; return; }

        if (cargoSide == 0)
            cargoSide = Mathf.DeltaAngle(truckYaw, yaw) >= 0 ? 1 : -1;
        var side = Quaternion.Euler(34f, truckYaw + 90f * cargoSide, 0);
        float room = Clearance(pivot, side * Vector3.back, 6f);
        if (room < 4f)
        {
            var other = Quaternion.Euler(34f, truckYaw - 90f * cargoSide, 0);
            float opposite = Clearance(pivot, other * Vector3.back, 6f);
            if (opposite > room + .5f) { side = other; room = opposite; cargoSide *= -1; }
        }
        if (room < requested && room < 3f) return;
        // Keep the safe heading when the old one is obstructed. Otherwise
        // stepping across the clearance threshold repeatedly flips WASD.
        if (requested < 3.2f && room >= 3.2f)
            yaw = truckYaw + 90f * cargoSide;
        wanted = side;
        length = Mathf.Clamp(length, 4.8f, 6f);
    }

    // Keep the horizontal heading (and WASD) independent of collision avoidance.
    // Probe higher views only when the regular boom would enter the character.
    Quaternion ClearView(Vector3 pivot, float length, out float limit)
    {
        limit = Clearance(pivot, orbit * Vector3.back, length);
        float minimum = Mathf.Min(length, ForkliftView ? 4.5f : 2.8f);
        if (limit >= minimum && extraPitch == 0f) return orbit;

        float pitch = Mathf.DeltaAngle(0f, orbit.eulerAngles.x);
        float heading = orbit.eulerAngles.y;
        float best = limit, rise = 0f;
        for (float step = 10f; best < minimum && step < 111f; step += 10f)
        {
            float angle = Mathf.Min(89f, pitch + step);
            var candidate = Quaternion.Euler(angle, heading, 0);
            float room = Clearance(pivot, candidate * Vector3.back, length);
            if (room > best) { best = room; rise = angle - pitch; }
            if (angle >= 89f) break;
        }
        extraPitch = Mathf.Clamp(Mathf.MoveTowards(extraPitch, rise, 130f * Time.deltaTime), rise, 89f - pitch);
        var rotation = Quaternion.Euler(pitch + extraPitch, heading, 0);
        limit = Clearance(pivot, rotation * Vector3.back, length);
        if (limit >= best) return rotation;
        extraPitch = rise;
        limit = best;
        return Quaternion.Euler(pitch + rise, heading, 0);
    }

    void LateUpdate()
    {
        if (!target || Time.timeScale <= 0f) { Capture(false); return; }
        bool changed = previous != target;
        if (changed)
        {
            previous = target;
            extraPitch = 0;
            pickup = target.GetComponent<WastePickup>();
            park = FindAnyObjectByType<ParkRestoration>();
            cargo = target.GetComponent<PlayerMovement>() ? FindAnyObjectByType<CargoMission>() : null;
            cargoSide = 0;
        }
        bool pointer = (pickup && pickup.Aiming) || (park && park.NeedsPointer);
        bool wasCaptured = captured;
        Capture(Application.isFocused && (!pointer || Input.GetMouseButton(1)));
        if (captured && wasCaptured)
            Look(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"), Input.mouseScrollDelta.y);

        Vector3 arm = ForkliftView ? new Vector3(0,5.95f,-4.65f) : offset - Vector3.up * 1.5f;
        float pitch = Mathf.Atan2(arm.y, -arm.z) * Mathf.Rad2Deg;
        tilt = Mathf.Clamp(pitch + tilt, -12f, 78f) - pitch;
        Quaternion wanted = Quaternion.Euler(pitch + tilt, yaw + (ForkliftView ? target.eulerAngles.y : 0), 0);
        Vector3 pivot = target.position + Vector3.up * 1.5f;
        if (ForkliftView) pivot += target.forward * .95f - Vector3.up * 1.15f;
        float length = Mathf.Max(2f, arm.magnitude * zoom);
        FrameCargo(pivot, ref wanted, ref length);
        float blend = 1f - Mathf.Exp(-smoothSpeed * 4 * Time.deltaTime);
        orbit = changed ? wanted : Quaternion.Slerp(orbit, wanted, blend);
        var rotation = ClearView(pivot, length, out float limit);
        Vector3 back = rotation * Vector3.back;
        distance = changed || limit < distance ? limit : Mathf.Lerp(distance, limit, blend * .5f);
        transform.SetPositionAndRotation(pivot + back * distance, rotation);
    }
}
