using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class TitleMenuController : MonoBehaviour
{
    [SerializeField] GameObject menuButtons;
    [SerializeField] GameObject settingsMenu;
    [SerializeField] Animator startAnimator;

    bool isStarting = false;
    float time = 0f;

    void Update()
    {
        if (settingsMenu.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseSettings();

        if (isStarting)
        {
            if (time < 4f)
                time += Time.deltaTime;
            else{
                GameSceneManager.LoadMainGame();
                isStarting = false;
            }
        }
    }

    public void StartGame()
    {
        startAnimator.SetTrigger("Zoom");
        isStarting = true;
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
