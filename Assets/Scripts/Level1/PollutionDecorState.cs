using UnityEngine;

// Stored on an EditorOnly object in the decorated scene. No gameplay logic.
[AddComponentMenu("")]
public sealed class PollutionDecorState : MonoBehaviour
{
    [HideInInspector] public GameObject[] parts;
    [HideInInspector] public bool ownsRoot, fog;
    [HideInInspector] public FogMode mode;
    [HideInInspector] public float density, intensity;
    [HideInInspector] public Color tint;
    [HideInInspector] public Light sun;
}
