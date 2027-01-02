
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public partial class WasteSortingManager : MonoBehaviour
{
    [Header("Score Settings")]
    public int score = 0;
    public int pointsPerCorrectSort = 10;

    [Header("Life Settings")]
    public int maxLives = 5;
    public int currentLives;

    [Header("Sorting Progress")]
    public int totalWasteItems = 5;
    public int sortedWasteItems = 0;

    [Header("UI Panels")]
    public GameObject gameOverPanel;
    public GameObject levelCompletePanel;

    [Header("Gameplay HUD")]
    public TMP_Text scoreText;
    public TMP_Text livesText;

    [Header("Time limit")]
    [Min(1)] public int timeLimitSeconds = 120;
    public float SecondsLeft { get; private set; }
    private EcoHUD hud;
    private int displayedSeconds = -1;
    private bool gameEnded = false;
    public bool GameEnded => gameEnded;

    private RecyclingConveyor conveyor;
    private FactoryEntrance entrance;
    public RecyclingAudio Sounds { get; private set; }
    private SortingProgressHUD progress;

    public void ShowProgress(System.Collections.Generic.Dictionary<WasteType, int> totals)
    {
        if (!scoreText || !scoreText.canvas) return;
        progress = gameObject.AddComponent<SortingProgressHUD>();
        progress.Build(this, totals);
        hud.SetTotals(totals);
    }

    private void Awake()
    {
        hud = gameObject.AddComponent<EcoHUD>();
        hud.Build(scoreText, this);
        scoreText.enabled=false;
        livesText.enabled=false;
        foreach (var image in scoreText.transform.parent.GetComponentsInChildren<UnityEngine.UI.Image>())
            if (image.transform == scoreText.transform.parent || image.transform == scoreText.transform || image.transform == livesText.transform) image.enabled=false;
        Sounds = gameObject.AddComponent<RecyclingAudio>();
        entrance = FindFirstObjectByType<FactoryEntrance>();
        var belt = GameObject.Find("Recycling_ConveyorBelt");
        if (!belt) return;
        conveyor = belt.AddComponent<RecyclingConveyor>();
        conveyor.enabled = false;
        if (!conveyor.Setup(this))
        {
            Debug.LogWarning("Conveyor model or factory door missing. Sorting will continue.", belt);
            Destroy(conveyor);
            conveyor = null;
        }
    }

    private void Start()
    {
        SecondsLeft = Mathf.Max(1, timeLimitSeconds);
        ShowTime();
        currentLives = maxLives;
        score = 0;
        sortedWasteItems = 0;
        gameEnded = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        UpdateHUD();
    }

    private void ShowTime()
    {
        int seconds = Mathf.CeilToInt(SecondsLeft);
        if (displayedSeconds == seconds) return;
        displayedSeconds = seconds;
        if (seconds > 0 && seconds <= 10) Sounds.Play("Tick");
    }

    private void LateUpdate()
    {
        // Once the player starts recycling, the automatic delivery cannot time out.
        if (gameEnded || (conveyor && (conveyor.Running || conveyor.Delivered >= totalWasteItems)))
        {
            if (progress) progress.Hide();
            return;
        }
        SecondsLeft = Mathf.Max(0f, SecondsLeft - Time.deltaTime);
        ShowTime();
        if (SecondsLeft > 0f) return;
        gameEnded = true;
        Debug.Log("Recycling time expired. Restarting Level 2.");
        RestartLevel();
    }

    public void CorrectSort(WasteItem item, RecyclingBin bin)
    {
        if (gameEnded) return;

        Sounds.Play("Correct");
        score += pointsPerCorrectSort;
        sortedWasteItems++;CampaignSave.Changed();
        Achievements.Sorted(sortedWasteItems,currentLives==maxLives,timeLimitSeconds-SecondsLeft);
        hud.Record(bin.acceptedWasteType);
        if (progress) progress.Record(bin.acceptedWasteType);

        Debug.Log("Correct Sorting! Score: " + score);

        UpdateHUD();

        if (conveyor) conveyor.Store(item, bin);
        else Destroy(item.gameObject);
        CheckCompletion();
    }

    public void CheckCompletion()
    {
        if (!gameEnded && sortedWasteItems >= totalWasteItems && (!conveyor || conveyor.Delivered == totalWasteItems))
        {
            if (entrance && conveyor)
            {
                entrance.Unlock(this);
                if (!entrance.AllDone || !entrance.Delivery || entrance.Delivery.Delivered != 4) return;
            }
            LevelComplete();
        }
    }

    public void ClearLoadingLane()
    {
        if (conveyor && entrance && entrance.AllDone)
            StartCoroutine(conveyor.Retract());
    }

    public void WrongSort()
    {
        if (gameEnded) return;

        Sounds.Play("Wrong");
        currentLives--;CampaignSave.Changed();

        Debug.Log("Wrong Sorting! Lives: " + currentLives);

        UpdateHUD();

        if (currentLives <= 0)
        {
            GameOver();
        }
    }

    private void UpdateHUD()
    {
        hud.Refresh();
    }


    private void GameOver()
    {
        gameEnded = true;

        Debug.Log("GAME OVER!");

        hud.Complete(totalWasteItems, true);
    }

    private void LevelComplete()
    {
        gameEnded = true;

        Sounds.Play("Victory");
        Debug.Log("LEVEL 2 COMPLETED!");

        hud.Complete(totalWasteItems);
    }

    public void RestartLevel()
    {
        CampaignSave.Restart();
        Time.timeScale = 1f;

        LevelLoading.Load(
            SceneManager.GetActiveScene().name
        );
    }
}
