
using UnityEngine;
using TMPro;

public class WasteScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text wasteScoreText;
    public GameObject levelCompletePanel;

    [Header("Waste Settings")]
    public Transform wasteParent;

    private EcoHUD hud;
    private DrainCleaning drains;
    private bool completed;
    private int totalWaste;
    private int collectedWaste;

    void Start()
    {
        hud = gameObject.AddComponent<EcoHUD>();
        hud.Build(wasteScoreText);
        wasteScoreText.enabled=false;
        totalWaste = 0;
        collectedWaste = 0;

        // Count all waste objects automatically
        foreach (Transform waste in wasteParent)
        {
            totalWaste++;
        }

        drains=gameObject.AddComponent<DrainCleaning>();
        drains.Setup(this,hud);
        UpdateScoreUI();

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }
    }

    public void CollectWaste()
    {
        collectedWaste++;

        UpdateScoreUI();

        CheckCompletion();
    }

    public void CheckCompletion()
    {
        if(completed || collectedWaste<totalWaste || totalWaste==0 || drains.Cleared<DrainCleaning.Count)return;
        completed=true;
        LevelCompleted();
    }

    void UpdateScoreUI()
    {
        hud.SetCount(collectedWaste,totalWaste);
    }

    void LevelCompleted()
    {
        Debug.Log("Level 1 Completed!");

        hud.Complete(totalWaste);
    }
}
