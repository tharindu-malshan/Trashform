
using UnityEngine;

public class Level2WasteSpawner : MonoBehaviour
{
    [Header("Waste Prefabs")]
    public GameObject plasticBottlePrefab;
    public GameObject sodaCanPrefab;
    public GameObject newspaperPrefab;
    public GameObject cardboardBoxPrefab;
    public GameObject glassBottlePrefab;

    [Header("Mixed Waste Pile Settings")]
    public Transform spawnPoint;
    public float pileRadius = 0.8f;
    public float spawnHeight = 0.3f;
    public float heightVariation = 0.1f;

    [Header("Sorting Manager")]
    public WasteSortingManager sortingManager;

    private void Start()
    {
        SpawnCollectedWaste();
    }

    private void SpawnCollectedWaste()
    {
        if (WasteInventoryManager.Instance == null)
        {
            Debug.LogWarning(
                "WasteInventoryManager not found!"
            );
            return;
        }

        if (spawnPoint == null)
        {
            Debug.LogWarning(
                "WasteSpawnPoint not assigned!"
            );
            return;
        }

        int total = 0;

        total += SpawnWaste(
            plasticBottlePrefab,
            WasteItemType.PlasticBottle
        );

        total += SpawnWaste(
            sodaCanPrefab,
            WasteItemType.SodaCan
        );

        total += SpawnWaste(
            newspaperPrefab,
            WasteItemType.Newspaper
        );

        total += SpawnWaste(
            cardboardBoxPrefab,
            WasteItemType.CardboardBox
        );

        total += SpawnWaste(
            glassBottlePrefab,
            WasteItemType.GlassBottle
        );

        if (sortingManager != null)
        {
            sortingManager.totalWasteItems = total;
        }

        Debug.Log("Level 2 Waste Spawned: " + total);
    }

    private int SpawnWaste(
        GameObject prefab,
        WasteItemType itemType
    )
    {
        int count =
            WasteInventoryManager.Instance.GetWasteCount(itemType);

        if (count <= 0)
            return 0;

        if (prefab == null)
        {
            Debug.LogWarning(
                "Missing prefab for " + itemType
            );
            return 0;
        }

        for (int i = 0; i < count; i++)
        {
            // Random position inside the mixed waste pile
            Vector2 randomOffset =
                Random.insideUnitCircle * pileRadius;

            Vector3 position =
                spawnPoint.position +
                new Vector3(
                    randomOffset.x,
                    spawnHeight +
                    Random.Range(0f, heightVariation),
                    randomOffset.y
                );

            // Random horizontal rotation
            Quaternion randomRotation =
                Quaternion.Euler(
                    0f,
                    Random.Range(0f, 360f),
                    0f
                );

            GameObject spawnedWaste = Instantiate(
                prefab,
                position,
                randomRotation
            );

            // Disable Level 1 collection behaviour
            WasteCollector collector =
                spawnedWaste.GetComponent<WasteCollector>();

            if (collector != null)
                collector.enabled = false;

            // Configure Level 2 sorting information
            WasteItem wasteItem =
                spawnedWaste.GetComponent<WasteItem>();

            if (wasteItem == null)
                wasteItem = spawnedWaste.AddComponent<WasteItem>();

            wasteItem.wasteType = GetWasteType(itemType);
            wasteItem.isSorted = false;
            wasteItem.wrongSortCounted = false;

            // Enable controlled physics
            ConfigureWastePhysics(spawnedWaste);
        }

        return count;
    }

    private WasteType GetWasteType(WasteItemType itemType)
    {
        switch (itemType)
        {
            case WasteItemType.PlasticBottle:
                return WasteType.Plastic;

            case WasteItemType.SodaCan:
                return WasteType.Metal;

            case WasteItemType.Newspaper:
            case WasteItemType.CardboardBox:
                return WasteType.Paper;

            case WasteItemType.GlassBottle:
                return WasteType.Glass;

            default:
                return WasteType.Plastic;
        }
    }

    private void ConfigureWastePhysics(GameObject waste)
    {
        // Disable Level 1 collection behaviour
        WasteCollector collector =
            waste.GetComponent<WasteCollector>();

        if (collector != null)
            collector.enabled = false;

        // Configure colliders
        Collider[] colliders =
            waste.GetComponentsInChildren<Collider>();

        foreach (Collider col in colliders)
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        // Add collider if none exists
        if (colliders.Length == 0)
        {
            BoxCollider box =
                waste.AddComponent<BoxCollider>();

            box.isTrigger = false;
        }

        // Configure Rigidbody
        Rigidbody rb = waste.GetComponent<Rigidbody>();

        if (rb == null)
            rb = waste.AddComponent<Rigidbody>();

        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Reduce uncontrolled movement
        rb.linearDamping = 4f;
        rb.angularDamping = 8f;

        // Improve collision stability
        rb.collisionDetectionMode =
            CollisionDetectionMode.Continuous;
    }
}
