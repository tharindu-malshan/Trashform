
using UnityEngine;

public class WasteItem : MonoBehaviour
{
    [Header("Waste Information")]
    public WasteType wasteType;

    [Header("Sorting Status")]
    public bool isSorted = false;

    [Header("Wrong Sorting Status")]
    public bool wrongSortCounted = false;

    public void MarkAsSorted()
    {
        isSorted = true;
    }

    public void MarkWrongSort()
    {
        wrongSortCounted = true;
    }
}
