
using UnityEngine;

public class Level2WasteSpawner : MonoBehaviour
{
    [Header("Waste Prefabs")]
    public GameObject plasticBottlePrefab;
    public GameObject sodaCanPrefab;
    public GameObject newspaperPrefab;
    public GameObject cardboardBoxPrefab;
    public GameObject glassBottlePrefab;

    [Header("Spawn Settings")]
    public Transform spawnPoint;
    public float spacing = 1.5f;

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
                "Waste Inventory Manager not found!"
            );
            return;
        }

        int total = 0;

        total += SpawnWaste(
            plasticBottlePrefab,
            WasteType.Plastic,
            total
        );

        total += SpawnWaste(
            sodaCanPrefab,
            WasteType.Metal,
            total
        );

        total += SpawnWaste(
            newspaperPrefab,
            WasteType.Paper,
            total
        );

        total += SpawnWaste(
            glassBottlePrefab,
            WasteType.Glass,
            total
        );

        if (sortingManager != null)
        {
            sortingManager.totalWasteItems = total;
        }

        Debug.Log(
            "Level 2 Waste Spawned: " + total
        );
    }

    private int SpawnWaste(
        GameObject prefab,
        WasteType type,
        int startIndex
    )
    {
        if (prefab == null || spawnPoint == null)
            return 0;

        int count =
            WasteInventoryManager.Instance.GetWasteCount(type);

        for (int i = 0; i < count; i++)
        {
            Vector3 position =
                spawnPoint.position +
                new Vector3(
                    (startIndex + i) * spacing,
                    0f,
                    0f
                );

            Instantiate(
                prefab,
                position,
                Quaternion.identity
            );
        }

        return count;
    }
}
