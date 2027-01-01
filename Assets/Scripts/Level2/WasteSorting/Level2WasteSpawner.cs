using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Level2WasteSpawner : MonoBehaviour
{
    [Header("Waste Prefabs")]
    public GameObject plasticBottlePrefab;
    public GameObject sodaCanPrefab;
    public GameObject newspaperPrefab;
    public GameObject cardboardBoxPrefab;
    public GameObject glassBottlePrefab;

    [Header("Mixed Waste Area")]
    public Transform spawnPoint;
    [SerializeField] private BoxCollider platform;
    [Min(1)] public int batchSize = 5;
    [Min(0.05f)] public float batchDelay = 0.25f;
    public float spawnHeight = 0.7f;
    public float heightVariation = 0.25f;

    [Header("Sorting Manager")]
    public WasteSortingManager sortingManager;

#if UNITY_EDITOR
    // Set once per Play session, including when domain reload is disabled.
    // A timer restart should keep the same test setup.
    private static bool startedInLevel2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void DetectTestScene()
    {
        startedInLevel2 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level2_Recycle";
    }
#endif

    private void Awake()
    {
        var player = FindFirstObjectByType<PlayerMovement>();
        if (player && !player.TryGetComponent<WastePickup>(out _))
            player.gameObject.AddComponent<WastePickup>();
    }

    private IEnumerator Start()
    {
        var inventory = WasteInventoryManager.Instance;
        bool useTestItems = false;
#if UNITY_EDITOR
        useTestItems = startedInLevel2 && (!inventory || inventory.GetTotalWasteCount() == 0);
        if (useTestItems) Debug.Log("Level 2 direct Play test: spawning five of each waste item.", this);
#endif
        if ((!inventory && !useTestItems) || !platform || !spawnPoint || !sortingManager)
        {
            Debug.LogWarning("Missing inventory, platform, spawn point or sorting manager.", this);
            yield break;
        }

        var queue = new List<(GameObject prefab, WasteType type, int id)>();
        void Add(GameObject prefab, WasteItemType item, WasteType type)
        {
            int count = useTestItems ? 5 : inventory.GetWasteCount(item);
            if (count > 0 && !prefab)
            {
                Debug.LogError("Missing prefab for " + item, this);
                return;
            }
            for (int i = 0; i < count; i++) queue.Add((prefab, type,queue.Count));
        }

        Add(plasticBottlePrefab, WasteItemType.PlasticBottle, WasteType.Plastic);
        Add(sodaCanPrefab, WasteItemType.SodaCan, WasteType.Metal);
        Add(newspaperPrefab, WasteItemType.Newspaper, WasteType.Paper);
        Add(cardboardBoxPrefab, WasteItemType.CardboardBox, WasteType.Paper);
        Add(glassBottlePrefab, WasteItemType.GlassBottle, WasteType.Glass);

        // Count the entire inventory before the first batch can be sorted.
        sortingManager.totalWasteItems = queue.Count;
        if (queue.Count == 0) yield break;

        var totals = new Dictionary<WasteType, int>();
        foreach (var entry in queue)
        {
            totals.TryGetValue(entry.type, out int count);
            totals[entry.type] = count + 1;
        }
        sortingManager.ShowProgress(totals);
        var save=CampaignSave.Take(2);
        sortingManager.items=new WasteItem[queue.Count];

        Bounds pad = platform.bounds;
        int side = Mathf.CeilToInt(Mathf.Sqrt(queue.Count));
        float cell = Mathf.Min(pad.size.x, pad.size.z) / side;
        var slots = new List<int>(side * side);
        for (int i = 0; i < side * side; i++) slots.Add(i);

        var delay = new WaitForSeconds(Mathf.Max(.05f, batchDelay));
        for (int i = 0; i < queue.Count; i++)
        {
            if (save==null && i > 0 && i % Mathf.Max(1, batchSize) == 0) yield return delay;
            int j = Random.Range(i, queue.Count);
            (queue[i], queue[j]) = (queue[j], queue[i]);
            int pick = Random.Range(0, slots.Count);
            int slot = slots[pick];
            slots.RemoveAt(pick);
            float mid = (side - 1) * .5f;
            Vector3 center = pad.center + new Vector3(slot % side - mid, 0, slot / side - mid) * cell;
            center.y = spawnPoint.position.y + spawnHeight + Random.Range(-heightVariation, heightVariation);
            sortingManager.items[queue[i].id]=Spawn(queue[i].prefab, queue[i].type, center, cell, pad.max.y);

            // Publish the resized, re-centered colliders before the next physics tick.
            if ((i + 1) % Mathf.Max(1, batchSize) == 0 || i + 1 == queue.Count)
                Physics.SyncTransforms();
        }
        if(save!=null){yield return null;sortingManager.Restore(save);}
        Debug.Log("Level 2 Waste Spawned: " + queue.Count);
    }

    private static WasteItem Spawn(GameObject prefab, WasteType type, Vector3 center, float cell, float surface)
    {
        var obj = Instantiate(prefab, center, Quaternion.Euler(0, 90 * Random.Range(0, 4), 0));
        if (obj.TryGetComponent(out WasteCollector collector)) collector.enabled = false;
        if (!obj.TryGetComponent(out WasteItem item)) item = obj.AddComponent<WasteItem>();
        item.wasteType = type;
        item.isSorted = item.wrongSortCounted = false;

        // Pickup triggers can be larger than the model and offset from its pivot.
        // Fit one physical box to the visible mesh on the Level 2 instance only.
        Bounds visual = default;
        bool found = false;
        foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled) continue;
            if (found) visual.Encapsulate(renderer.bounds);
            else visual = renderer.bounds;
            found = true;
        }
        if (!found)
        {
            Debug.LogError("No visible mesh on " + prefab.name, obj);
            Destroy(obj);
            return null;
        }

        foreach (var col in obj.GetComponentsInChildren<Collider>()) col.enabled = false;
        if (!obj.TryGetComponent(out BoxCollider box)) box = obj.AddComponent<BoxCollider>();
        Transform root = obj.transform;
        box.center = root.InverseTransformPoint(visual.center);
        Vector3 size = root.InverseTransformVector(visual.size);
        box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        box.isTrigger = false;
        box.enabled = false;

        float fit = Mathf.Min(1f, cell * .88f / Mathf.Max(visual.size.x, visual.size.z, .001f));
        root.localScale *= fit;
        center.y = Mathf.Max(center.y, surface + visual.extents.y * fit + .1f);
        root.position = center - root.TransformVector(box.center);

        box.enabled = true;

        if (!obj.TryGetComponent(out Rigidbody body)) body = obj.AddComponent<Rigidbody>();
        body.ResetCenterOfMass();
        body.ResetInertiaTensor();
        body.isKinematic = false;
        body.useGravity = true;
        body.linearDamping = 4f;
        body.angularDamping = 8f;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        return item;
    }
}
