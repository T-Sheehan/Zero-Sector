using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject pausePanel;

    private bool isPaused;

    public bool IsPaused => isPaused;

    private void Start()
    {
        pausePanel.SetActive(false);
        isPaused = false;
    }

    private void Update()
    {
        if (SectorRunManager.Instance != null &&
            SectorRunManager.Instance.IsRunEnded)
        {
            if (isPaused)
            {
                pausePanel.SetActive(false);
                isPaused = false;
            }

            return;
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (SectorRunManager.Instance != null &&
            SectorRunManager.Instance.IsRunEnded)
        {
            return;
        }

        isPaused = true;

        pausePanel.SetActive(true);

        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (SectorRunManager.Instance != null &&
            SectorRunManager.Instance.IsRunEnded)
        {
            return;
        }

        isPaused = false;

        pausePanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void RestartGame()
    {
        if (SectorRunManager.Instance != null)
        {
            SectorRunManager.Instance.RestartRun();
        }
    }

    public void QuitGame()
    {
        if (SectorRunManager.Instance != null)
        {
            SectorRunManager.Instance.QuitGame();
        }
    }
}