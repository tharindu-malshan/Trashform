
using UnityEngine;
using System.Collections.Generic;

public class WasteInventoryManager : MonoBehaviour
{
    public static WasteInventoryManager Instance;

    private Dictionary<WasteItemType, int> collectedWaste =
        new Dictionary<WasteItemType, int>();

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

    public void AddWaste(WasteItemType itemType)
    {
        if (!collectedWaste.ContainsKey(itemType))
        {
            collectedWaste[itemType] = 0;
        }

        collectedWaste[itemType]++;

        Debug.Log(
            "Collected " + itemType +
            " | Total: " + collectedWaste[itemType]
        );
    }

    public int GetWasteCount(WasteItemType itemType)
    {
        if (collectedWaste.ContainsKey(itemType))
        {
            return collectedWaste[itemType];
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
