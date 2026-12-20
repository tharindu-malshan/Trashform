
using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    [Header("Bin Settings")]
    public WasteType acceptedWasteType;

    [Header("Sorting Manager")]
    public WasteSortingManager sortingManager;

    private void Start()
    {
        if (sortingManager == null)
        {
            sortingManager =
                FindFirstObjectByType<WasteSortingManager>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Sort(other.GetComponentInParent<WasteItem>());
    }

    public void Sort(WasteItem waste)
    {

        if (waste == null || waste.isSorted)
            return;

        if (sortingManager == null)
        {
            Debug.LogWarning("WasteSortingManager not found!");
            return;
        }

        if (sortingManager.GameEnded) return;
        if (waste.wasteType == acceptedWasteType)
        {
            waste.MarkAsSorted();

            sortingManager.CorrectSort(waste, this);
        }
        else
        {
            if (!waste.wrongSortCounted)
            {
                waste.MarkWrongSort();

                sortingManager.WrongSort();
            }
        }
    }
}
