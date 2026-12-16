using UnityEngine;

// On an EditorOnly child of the staged district. Kept across scene saves.
[AddComponentMenu("")]
public sealed class CityRedesignState : MonoBehaviour
{
    [HideInInspector] public int phase, revision;
    [HideInInspector] public bool applied;
    [HideInInspector] public GameObject environment, decor;
    [HideInInspector] public bool environmentActive, decorActive;
    [HideInInspector] public Transform[] pickups;
    [HideInInspector] public Vector3[] positions;
    [HideInInspector] public Light sun;
    [HideInInspector] public Quaternion rotation;
    [HideInInspector] public Color sunlight, haze;
    [HideInInspector] public float intensity, shadowStrength, density;
    [HideInInspector] public LightShadows shadows;
    [HideInInspector] public bool fog;
    [HideInInspector] public FogMode fogMode;
}
