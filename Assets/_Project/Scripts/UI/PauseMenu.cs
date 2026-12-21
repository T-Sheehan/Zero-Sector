using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject mobileControls;

    [Header("References")]
    [SerializeField] private PlayerInputHandler playerInput;

    private bool isPaused;
    private bool deathHandled;
    private bool restoreMobileControls;

    public bool IsPaused => isPaused;

    private bool RunEnded =>
        SectorRunManager.Instance != null &&
        SectorRunManager.Instance.IsRunEnded;

    private void Start()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void Update()
    {
        if (RunEnded)
        {
            HandleDeath();
            return;
        }

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (RunEnded)
            return;

        if (settingsPanel.activeSelf)
        {
            CloseSettings();
            return;
        }

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (RunEnded || isPaused)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        if (playerInput != null)
            playerInput.ClearGameplayInput();

        if (mobileControls != null)
        {
            restoreMobileControls = mobileControls.activeSelf;
            mobileControls.SetActive(false);
        }

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (RunEnded || !isPaused)
            return;

        isPaused = false;

        settingsPanel.SetActive(false);
        pausePanel.SetActive(false);

        if (playerInput != null)
            playerInput.ClearGameplayInput();

        Time.timeScale = 1f;

        if (mobileControls != null)
            mobileControls.SetActive(restoreMobileControls);
    }

    public void OpenSettings()
    {
        if (RunEnded)
            return;

        if (!isPaused)
            PauseGame();

        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        GameSettings.Save();

        settingsPanel.SetActive(false);

        if (!RunEnded && isPaused)
            pausePanel.SetActive(true);
    }

    private void HandleDeath()
    {
        if (deathHandled)
            return;

        deathHandled = true;
        isPaused = false;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        if (mobileControls != null)
            mobileControls.SetActive(false);

        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        GameSettings.Save();

        if (SectorRunManager.Instance != null)
            SectorRunManager.Instance.RestartRun();
    }

    public void QuitGame()
    {
        GameSettings.Save();

        if (SectorRunManager.Instance != null)
            SectorRunManager.Instance.QuitGame();
    }
}