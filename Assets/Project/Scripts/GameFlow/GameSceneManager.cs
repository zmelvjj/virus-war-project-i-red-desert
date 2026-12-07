using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameSceneManager
{
    const string TitleScene = "Assets/Scenes/TitleScene.unity";
    const string MainGameScene = "Assets/Scenes/SampleScene.unity";
    const string EncyclopediaScene = "Assets/Scenes/GuideScene.unity";

    static AsyncOperation s_SceneLoad;

    public static void LoadTitle() => Load(TitleScene);
    public static void LoadMainGame() => Load(MainGameScene);
    public static void LoadEncyclopedia() => Load(EncyclopediaScene);

    public static void Quit()
    {
        if (s_SceneLoad != null && !s_SceneLoad.isDone)
            return;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Load(string scene)
    {
        if (s_SceneLoad != null && !s_SceneLoad.isDone)
            return;

        if (SaveManager.HasInstance)
            SaveManager.Instance.Save();

#if UNITY_EDITOR
        ClearOutgoingSceneSelection();
#endif
        s_SceneLoad = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        s_SceneLoad.completed += _ => Time.timeScale = 1f;
    }

#if UNITY_EDITOR
    static void ClearOutgoingSceneSelection()
    {
        // Release Inspector previews before the scene unload destroys their targets.
        var outgoingScene = SceneManager.GetActiveScene();
        var selection = UnityEditor.Selection.objects;
        var remaining = System.Array.FindAll(selection, item => item switch
        {
            GameObject gameObject => gameObject.scene != outgoingScene,
            Component component => component.gameObject.scene != outgoingScene,
            _ => true
        });

        if (remaining.Length != selection.Length)
            UnityEditor.Selection.objects = remaining;
    }
#endif
}
