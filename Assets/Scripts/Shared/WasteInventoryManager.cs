
using UnityEngine;
using System.Collections.Generic;

public class WasteInventoryManager : MonoBehaviour
{
    public static WasteInventoryManager Instance;

    private Dictionary<WasteType, int> collectedWaste =
        new Dictionary<WasteType, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
    }

    public void AddWaste(WasteType type)
    {
        if (!collectedWaste.ContainsKey(type))
        {
            collectedWaste[type] = 0;
        }

        collectedWaste[type]++;

        Debug.Log(
            "Collected " + type +
            " | Total: " + collectedWaste[type]
        );
    }

    public int GetWasteCount(WasteType type)
    {
        if (collectedWaste.ContainsKey(type))
        {
            return collectedWaste[type];
        }

        return 0;
    }

    public int GetTotalWasteCount()
    {
        int total = 0;

        foreach (int count in collectedWaste.Values)
        {
            total += count;
        }

        return total;
    }

    public void ClearInventory()
    {
        collectedWaste.Clear();
    }
}
