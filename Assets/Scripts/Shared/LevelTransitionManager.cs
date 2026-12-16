
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelTransitionManager : MonoBehaviour
{
    public void LoadLevel2()
    {
        // Restore normal game speed
        Time.timeScale = 1f;

        // Check inventory manager
        if (WasteInventoryManager.Instance == null)
        {
            Debug.LogWarning(
                "WasteInventoryManager not found!"
            );
        }

        // Load Level 2
        SceneManager.LoadScene("Level2_Recycle");
    }
}
