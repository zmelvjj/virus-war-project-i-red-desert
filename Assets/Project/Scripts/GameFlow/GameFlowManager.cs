using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameFlowManager : MonoBehaviour
{
    [SerializeField] GameStaminaController staminaController;
    [SerializeField] GameFlowUIController uiController;

    bool m_HasState;
    bool m_IsPaused;
    float m_TimeScaleBeforePause = 1f;
    float m_CombatTime;

    public static GameFlowManager Instance { get; private set; }
    public static bool HasInstance => Instance != null;
    public static bool IsPaused => HasInstance && Instance.m_IsPaused;
    public static bool IsMainGameState =>
        HasInstance
        && Instance.m_HasState
        && Instance.CurrentState == GameFlowState.MainGame;
    public static bool IsMainGame =>
        IsMainGameState && !IsPaused;
    public static bool IsCombatActive => IsMainGame
        && (SpecialStageManager.Instance == null || !SpecialStageManager.Instance.IsClearing);
    public static float CombatTime => HasInstance ? Instance.m_CombatTime : 0f;

    public GameFlowState CurrentState { get; private set; }
    public GameStaminaController StaminaController => staminaController;

    public event Action<GameFlowState> OnGameFlowStateChanged;
    public event Action OnRunRestarted;
    public event Action OnGameOver;
    public event Action<bool> OnPauseChanged;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        staminaController.StaminaDepleted += HandleStaminaDepleted;
    }

    IEnumerator Start()
    {
        if (RunManager.HasInstance)
            yield return RunManager.Instance.Initialize();

        while (SaveManager.HasInstance && !SaveManager.Instance.IsLoaded)
            yield return null;

        uiController.InitializeSkillTree();
        staminaController.BeginRun();
        ChangeState(GameFlowState.MainGame);
        if (RunManager.HasInstance)
            RunManager.Instance.BeginPreparedRun();

        if (SaveManager.HasInstance && !SaveManager.Instance.HasSavedGame)
            SaveManager.Instance.Save();
    }

    void OnDisable()
    {
        staminaController.StaminaDepleted -= HandleStaminaDepleted;
    }

    void Update()
    {
        if (IsCombatActive)
            m_CombatTime += Time.deltaTime;
    }

    void OnDestroy()
    {
        if (m_IsPaused)
            Time.timeScale = m_TimeScaleBeforePause;

        if (Instance == this)
            Instance = null;
    }

    public void SetPaused(bool paused)
    {
        if (m_IsPaused == paused)
            return;

        m_IsPaused = paused;
        if (paused)
        {
            m_TimeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = m_TimeScaleBeforePause;
        }

        OnPauseChanged?.Invoke(paused);
    }

    public void ResumeGame()
    {
        SetPaused(false);
    }

    internal static IEnumerator WaitForUnpausedSeconds(float seconds)
    {
        do
        {
            yield return null;
            if (!IsPaused)
                seconds -= Time.deltaTime;
        }
        while (seconds > 0f || IsPaused);
    }

    public void ChangeState(GameFlowState state)
    {
        if (state != GameFlowState.MainGame && m_IsPaused)
            SetPaused(false);

        if (m_HasState && CurrentState == state)
            return;

        m_HasState = true;
        CurrentState = state;
        if (state == GameFlowState.MainGame && DNAWallet.HasInstance)
            DNAWallet.Instance.BeginRun();
        else if (state == GameFlowState.GameOver && DNADropSystem.HasInstance)
            DNADropSystem.Instance.CollectAllImmediately();

        uiController.ApplyState(state);
        OnGameFlowStateChanged?.Invoke(state);

        if (state == GameFlowState.GameOver)
            OnGameOver?.Invoke();
    }

    public void OpenUpgrade()
    {
        ChangeState(GameFlowState.Upgrade);
    }

    public void RestartRun()
    {
        SetPaused(false);
        if (RunManager.HasInstance)
            RunManager.Instance.PrepareNextRun();

        m_CombatTime = 0f;
        staminaController.BeginRun();
        OnRunRestarted?.Invoke();
        ChangeState(GameFlowState.MainGame);
        if (RunManager.HasInstance)
            RunManager.Instance.BeginPreparedRun();
    }

    public void EndRun()
    {
        if (CurrentState != GameFlowState.MainGame)
            return;

        FinishRun();
    }

    public void CompleteSpecialRun()
    {
        if (!IsMainGameState || RunManager.IsNormalRun)
            return;

        if (uiController.TryShowAugmentSelection(FinishRun))
            ChangeState(GameFlowState.AugmentSelection);
        else
            FinishRun();
    }

    void FinishRun()
    {
        if (RunManager.HasInstance)
            RunManager.Instance.NotifyRunEnded();

        ChangeState(GameFlowState.GameOver);
    }

    void HandleStaminaDepleted()
    {
        if (CurrentState == GameFlowState.MainGame
            && (SpecialStageManager.Instance == null || !SpecialStageManager.Instance.IsClearing))
            EndRun();
    }
}
