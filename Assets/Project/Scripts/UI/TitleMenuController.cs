using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class TitleMenuController : MonoBehaviour
{
    [SerializeField] GameObject menuButtons;
    [SerializeField] GameObject settingsMenu;
    [SerializeField] Animator startAnimator;
    [SerializeField] GameObject startButton;
    [SerializeField] GameObject continueButton;
    [SerializeField] GameObject newGameButton;
    [SerializeField] GameObject newGameConfirmation;
    [SerializeField] GameObject resetError;

    bool m_IsStarting;
    float m_StartTime;

    IEnumerator Start()
    {
        while (SaveManager.HasInstance && !SaveManager.Instance.IsLoaded)
            yield return null;

        RefreshPlayButtons();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (newGameConfirmation.activeSelf)
                CancelNewGame();
            else if (settingsMenu.activeSelf)
                CloseSettings();
        }

        if (!m_IsStarting)
            return;

        m_StartTime += Time.deltaTime;
        if (m_StartTime >= 4f)
        {
            GameSceneManager.LoadMainGame();
            enabled = false;
        }
    }

    void RefreshPlayButtons()
    {
        var hasSavedGame = SaveManager.HasInstance && SaveManager.Instance.HasSavedGame;
        startButton.SetActive(!hasSavedGame);
        continueButton.SetActive(hasSavedGame);
        newGameButton.SetActive(hasSavedGame);
    }

    public void StartGame()
    {
        if (m_IsStarting)
            return;

        m_IsStarting = true;
        menuButtons.SetActive(false);
        startAnimator.SetTrigger("Zoom");
    }

    public void OpenNewGameConfirmation()
    {
        menuButtons.SetActive(false);
        resetError.SetActive(false);
        newGameConfirmation.SetActive(true);
    }

    public void CancelNewGame()
    {
        newGameConfirmation.SetActive(false);
        menuButtons.SetActive(true);
    }

    public void ConfirmNewGame()
    {
        if (!newGameConfirmation.activeSelf)
            return;

        if (!SaveManager.Instance.TryResetProgress())
        {
            resetError.SetActive(true);
            return;
        }

        newGameConfirmation.SetActive(false);
        StartGame();
    }

    public void OpenEncyclopedia() => GameSceneManager.LoadEncyclopedia();

    public void QuitGame() => GameSceneManager.Quit();

    public void OpenSettings()
    {
        menuButtons.SetActive(false);
        settingsMenu.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsMenu.SetActive(false);
        menuButtons.SetActive(true);
    }
}
