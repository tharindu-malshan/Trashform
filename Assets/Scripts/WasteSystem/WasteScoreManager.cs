
using UnityEngine;
using TMPro;

public partial class WasteScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text wasteScoreText;
    public GameObject levelCompletePanel;

    [Header("Waste Settings")]
    public Transform wasteParent;

    private EcoHUD hud;
    [SerializeField] private DrainCleaning drains;
    [SerializeField] private AnimalRescue rescue;
    [SerializeField] private StreetCleaning washing;
    private bool completed;
    private int totalWaste;
    private int collectedWaste;

    void Start()
    {
        gameObject.AddComponent<CityAudio>();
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

        drains.Setup(this,hud);
        rescue.Setup(this,hud);
        washing.Setup(this,hud);
        UpdateScoreUI();

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }
    }

    public float Fraction => collectedWaste / (float)Mathf.Max(1,totalWaste);

    public void CollectWaste()
    {
        collectedWaste++;if(collectedWaste==25)Achievements.Award(Badge.CityCleaner);
        CampaignSave.Changed();

        UpdateScoreUI();

        CheckCompletion();
    }

    public void CheckCompletion()
    {
        if(completed || collectedWaste<totalWaste || totalWaste==0 || drains.Cleared<DrainCleaning.Count || !rescue.Complete || !washing.Complete)return;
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
        CampaignSave.CityCleaned(collectedWaste,drains.Cleared,rescue.Saved,washing.Washed);

        CityAudio.Live?.Finish();
        hud.Complete(totalWaste);
    }
}
