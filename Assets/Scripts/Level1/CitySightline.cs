using UnityEngine;
using UnityEngine.Rendering;

// Only attached to generated buildings. Keep their shadows when they obscure the Player.
[DefaultExecutionOrder(500)]
public sealed class CitySightline : MonoBehaviour
{
    public Transform viewer, player;
    Renderer[] walls;
    Bounds bounds;
    bool cut;

    void Awake()
    {
        walls = GetComponentsInChildren<Renderer>();
        if (walls.Length == 0) return;
        bounds = walls[0].bounds;
        foreach (var wall in walls) bounds.Encapsulate(wall.bounds);
        bounds.Expand(.6f);
    }

    void LateUpdate()
    {
        if (!viewer || !player) { Cut(false); return; }
        Vector3 delta = player.position + Vector3.up - viewer.position;
        Cut(bounds.IntersectRay(new Ray(viewer.position, delta), out float d) && d < delta.magnitude);
    }

    void OnDisable() => Cut(false);

    void Cut(bool value)
    {
        if (cut == value) return;
        cut = value;
        foreach (var wall in walls)
            if (wall) wall.shadowCastingMode = cut ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }
}
