using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("References")]
    public GameObject pausePanel;
    public GameManagerScript gameManager;

    [Header("Player and Camera Scripts")]
    public MonoBehaviour[] scriptsToDisable;

    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";

    private bool[] previousScriptStates;

    void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManagerScript>();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused || gameManager == null)
            return;

        // Avoid interrupting the shop or end-game screens.
        if (!gameManager.isPlaying || AccessShop.IsShopOpen)
            return;

        IsPaused = true;

        Time.timeScale = 0f;

        previousScriptStates = new bool[scriptsToDisable.Length];

        for (int i = 0; i < scriptsToDisable.Length; i++)
        {
            if (scriptsToDisable[i] == null)
                continue;

            previousScriptStates[i] = scriptsToDisable[i].enabled;
            scriptsToDisable[i].enabled = false;
        }

        if (pausePanel != null)
            pausePanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        Time.timeScale = 1f;

        for (int i = 0; i < scriptsToDisable.Length; i++)
        {
            if (scriptsToDisable[i] != null)
                scriptsToDisable[i].enabled = previousScriptStates[i];
        }

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void RestartGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void ReturnToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}