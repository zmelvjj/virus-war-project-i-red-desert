using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class GameSceneManager
{
    const string TitleScene = "Assets/Scenes/TitleScene.unity";
    const string MainGameScene = "Assets/Scenes/SampleScene.unity";
    const string EncyclopediaScene = "Assets/Scenes/GuideScene.unity";
    const string EndingScene = "";

    static AsyncOperation s_SceneLoad;
    static GuideVisit s_GuideVisit;
    static bool s_IsPreparingSceneLoad;

    public static bool IsEncyclopediaOpenFromGame => s_GuideVisit != null;
    public static bool HasEndingScene => !string.IsNullOrWhiteSpace(EndingScene);
    static bool IsChangingScene => s_IsPreparingSceneLoad || s_SceneLoad is { isDone: false };

    public static void LoadTitle() => Load(TitleScene);
    public static void LoadMainGame() => Load(MainGameScene);
    public static void LoadEncyclopedia() => Load(EncyclopediaScene);

    public static void LoadEnding()
    {
        if (HasEndingScene)
            Load(EndingScene);
    }

    public static void LoadEncyclopediaFromPauseMenu()
    {
        if (!GameFlowManager.IsPaused || s_GuideVisit != null
            || IsChangingScene)
            return;

        var gameScene = SceneManager.GetActiveScene();
        s_SceneLoad = SceneManager.LoadSceneAsync(EncyclopediaScene, LoadSceneMode.Additive);
        if (s_SceneLoad == null)
            return;

        s_GuideVisit = new GuideVisit(gameScene);
        SceneManager.sceneUnloaded += HandleGuideVisitSceneUnloaded;
        s_SceneLoad.completed += _ =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath(EncyclopediaScene));
            Time.timeScale = 1f;
        };
    }

    public static void ExitEncyclopedia()
    {
        if (s_GuideVisit == null)
        {
            LoadTitle();
            return;
        }

        if (IsChangingScene)
            return;

#if UNITY_EDITOR
        ClearOutgoingSceneSelection();
#endif
        Time.timeScale = 0f;
        SceneManager.SetActiveScene(s_GuideVisit.GameScene);
        s_SceneLoad = SceneManager.UnloadSceneAsync(EncyclopediaScene);
    }

    static void HandleGuideVisitSceneUnloaded(Scene scene)
    {
        if (scene.path != EncyclopediaScene && scene != s_GuideVisit.GameScene)
            return;

        if (s_GuideVisit.GameScene.isLoaded && GameFlowManager.IsPaused)
            Time.timeScale = 0f;

        EndGuideVisit();
    }

    static void EndGuideVisit()
    {
        SceneManager.sceneUnloaded -= HandleGuideVisitSceneUnloaded;
        s_GuideVisit?.RestoreGamePresentation();
        s_GuideVisit = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSceneTransition()
    {
        EndGuideVisit();
        s_SceneLoad = null;
        s_IsPreparingSceneLoad = false;
    }

    public static void Quit()
    {
        if (IsChangingScene)
            return;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static async void Load(string scene)
    {
        if (s_GuideVisit != null || IsChangingScene)
            return;

        s_IsPreparingSceneLoad = true;
        var exitToken = Application.exitCancellationToken;
        try
        {
            if (SaveManager.HasInstance)
                SaveManager.Instance.Save();

            var webcam = Object.FindAnyObjectByType<WebcamProvider>();
            if (webcam != null && webcam.gameObject.scene == SceneManager.GetActiveScene())
                await webcam.ShutdownBeforeSceneLoad(exitToken);

            exitToken.ThrowIfCancellationRequested();
#if UNITY_EDITOR
            ClearOutgoingSceneSelection();
#endif
            s_SceneLoad = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            s_SceneLoad.completed += _ => Time.timeScale = 1f;
        }
        catch (System.OperationCanceledException) when (exitToken.IsCancellationRequested)
        {
        }
        finally
        {
            s_IsPreparingSceneLoad = false;
        }
    }

    sealed class GuideVisit
    {
        readonly List<Behaviour> m_DisabledPresentation = new();
        readonly List<Renderer> m_HiddenRenderers = new();
        readonly List<(Animator animator, float speed)> m_PausedAnimators = new();
        readonly List<ParticleSystem> m_PausedParticles = new();
        readonly List<AudioSource> m_PausedAudio = new();
        readonly SimulationMode m_PhysicsMode = Physics.simulationMode;

        public Scene GameScene { get; }

        public GuideVisit(Scene gameScene)
        {
            GameScene = gameScene;
            Physics.simulationMode = SimulationMode.Script;

            foreach (var root in gameScene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy)
                    continue;

                foreach (var behaviour in root.GetComponentsInChildren<Behaviour>())
                {
                    if (!behaviour.isActiveAndEnabled)
                        continue;

                    switch (behaviour)
                    {
                        case Camera or Canvas or BaseRaycaster or EventSystem or Light or AudioListener or Volume:
                            behaviour.enabled = false;
                            m_DisabledPresentation.Add(behaviour);
                            break;
                        case Animator animator:
                            m_PausedAnimators.Add((animator, animator.speed));
                            animator.speed = 0f;
                            break;
                        case AudioSource source when source.isPlaying:
                            source.Pause();
                            m_PausedAudio.Add(source);
                            break;
                    }
                }

                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.forceRenderingOff)
                        continue;

                    renderer.forceRenderingOff = true;
                    m_HiddenRenderers.Add(renderer);
                }

                foreach (var particles in root.GetComponentsInChildren<ParticleSystem>())
                {
                    if (!particles.isPlaying)
                        continue;

                    particles.Pause(false);
                    m_PausedParticles.Add(particles);
                }
            }
        }

        public void RestoreGamePresentation()
        {
            Physics.simulationMode = m_PhysicsMode;
            foreach (var behaviour in m_DisabledPresentation)
                if (behaviour != null)
                    behaviour.enabled = true;
            foreach (var renderer in m_HiddenRenderers)
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            foreach (var (animator, speed) in m_PausedAnimators)
                if (animator != null)
                    animator.speed = speed;
            foreach (var particles in m_PausedParticles)
                if (particles != null)
                    particles.Play(false);
            foreach (var source in m_PausedAudio)
                if (source != null)
                    source.UnPause();
        }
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
