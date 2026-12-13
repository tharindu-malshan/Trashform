
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class WasteSortingManager : MonoBehaviour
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

    private bool gameEnded = false;

    private void Start()
    {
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

    public void CorrectSort()
    {
        if (gameEnded) return;

        score += pointsPerCorrectSort;
        sortedWasteItems++;

        Debug.Log("Correct Sorting! Score: " + score);

        UpdateHUD();

        if (sortedWasteItems >= totalWasteItems)
        {
            LevelComplete();
        }
    }

    public void WrongSort()
    {
        if (gameEnded) return;

        currentLives--;

        Debug.Log("Wrong Sorting! Lives: " + currentLives);

        UpdateHUD();

        if (currentLives <= 0)
        {
            GameOver();
        }
    }

    private void UpdateHUD()
    {
        if (scoreText != null)
            scoreText.text = "SCORE: " + score;

        if (livesText != null)
            livesText.text = "LIVES: " + currentLives;
    }

    private void GameOver()
    {
        gameEnded = true;

        Debug.Log("GAME OVER!");

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    private void LevelComplete()
    {
        gameEnded = true;

        Debug.Log("LEVEL 2 COMPLETED!");

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(true);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}
