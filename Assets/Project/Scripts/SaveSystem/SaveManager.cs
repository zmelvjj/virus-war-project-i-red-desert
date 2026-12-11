using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SaveManager : MonoBehaviour
{
    const int k_CurrentVersion = 2;
    const string k_SaveFileName = "game_save.json";

    GameSaveData m_CurrentData;
    bool m_IsApplyingData;
    bool m_SkillTreeApplied;
    bool m_HasLoaded;

    GameSettings m_GameSettings;
    PlayerStats m_PlayerStats;
    SkillTreeManager m_SkillTreeManager;
    GameFlowManager m_GameFlowManager;
    DNAWallet m_AppliedWallet;
    PlayerStats m_AppliedPlayerStats;
    AugmentManager m_AppliedAugmentManager;

    public static SaveManager Instance { get; private set; }
    public static bool HasInstance => Instance != null;
    public bool IsLoaded => m_HasLoaded;
    public bool HasSavedGame => m_HasLoaded && m_CurrentData.hasStartedGame;
    public bool EndingUnlocked => m_HasLoaded && m_CurrentData.endingUnlocked;
    public StageProgressSaveData StageProgress => m_CurrentData.stageProgress;
    public SpecialStageProgressSaveData SpecialStageProgress =>
        m_CurrentData.specialStageProgress;

    public string SavePath => SaveFilePath;

    static string SaveFilePath => Path.Combine(
        Application.persistentDataPath,
        k_SaveFileName);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        RefreshRuntimeEvents();
        Load();
    }

    void OnApplicationQuit()
    {
        Save();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        DetachRuntimeEvents();

        if (Instance == this)
            Instance = null;
    }

    public void Save()
    {
        TrySave();
    }

    public bool TrySave()
    {
        if (m_IsApplyingData || !m_HasLoaded)
            return false;

        var data = CollectRuntimeData();
        if (!WriteData(data))
            return false;

        m_CurrentData = data;
        return true;
    }

    public void Load()
    {
        var createdDefault = !File.Exists(SavePath);
        m_CurrentData = createdDefault
            ? CreateDefaultSave()
            : ReadData() ?? CreateDefaultSave();
        Normalize(m_CurrentData);

        m_HasLoaded = true;
        m_IsApplyingData = true;
        m_SkillTreeApplied = false;
        m_AppliedWallet = null;
        m_AppliedPlayerStats = null;
        m_AppliedAugmentManager = null;

        ApplyLoadedDataToAvailableSystems();
        m_GameSettings?.Apply(m_CurrentData.settings);

        m_IsApplyingData = false;
        TryApplySkillTree();

        if (createdDefault)
            WriteData(m_CurrentData);
    }

    public bool TryResetProgress()
    {
        if (!m_HasLoaded || m_IsApplyingData)
            return false;

        var data = CreateDefaultSave();
        data.settings = m_CurrentData.settings;
        if (!WriteData(data))
            return false;

        m_CurrentData = data;
        return true;
    }

    static GameSaveData CreateDefaultSave()
    {
        return new GameSaveData
        {
            version = k_CurrentVersion,
            currentDNA = 0,
            player = new PlayerSaveData(),
            skillTree = new SkillTreeSaveData(),
            settings = new SettingsSaveData
            {
                cameraVisible = true,
                damageDisplayVisible = true
            },
            specialStageProgress = new SpecialStageProgressSaveData()
        };
    }

    GameSaveData CollectRuntimeData()
    {
        var data = CreateDefaultSave();
        data.hasStartedGame = m_CurrentData.hasStartedGame || GameFlowManager.IsMainGameState;
        data.endingUnlocked = m_CurrentData.endingUnlocked;
        data.currentDNA = DNAWallet.HasInstance
            ? DNAWallet.Instance.CurrentDNA
            : m_CurrentData.currentDNA;

        if (PlayerStats.HasInstance)
        {
            foreach (var modifier in PlayerStats.Instance.PersistentModifiers)
            {
                data.player.persistentModifiers.Add(
                    new PersistentStatModifierSaveData
                    {
                        sourceId = modifier.SourceNodeGuid,
                        statType = modifier.Stat,
                        operation = modifier.Operation,
                        value = modifier.Value
                    });
            }
        }
        else
        {
            data.player.persistentModifiers.AddRange(
                m_CurrentData.player.persistentModifiers);
        }

        if (SkillTreeManager.HasInstance
            && SkillTreeManager.Instance.IsInitialized)
        {
            foreach (var nodeData in SkillTreeManager.Instance.TreeData.Nodes)
            {
                if (SkillTreeManager.Instance.GetState(nodeData.Guid)
                    == SkillNodeState.Unlocked)
                {
                    data.skillTree.unlockedNodeGuids.Add(nodeData.Guid);
                }
            }
        }
        else
        {
            data.skillTree.unlockedNodeGuids.AddRange(
                m_CurrentData.skillTree.unlockedNodeGuids);
        }

        if (GameSettings.HasInstance)
        {
            data.settings.cameraVisible = GameSettings.Instance.CameraVisible;
            data.settings.damageDisplayVisible =
                GameSettings.Instance.DamageDisplayVisible;
            data.settings.cameraShakeEnabled = GameSettings.Instance.CameraShakeEnabled;
            data.settings.soundVolume = GameSettings.Instance.SoundVolume;
        }
        else
        {
            data.settings.cameraVisible = m_CurrentData.settings.cameraVisible;
            data.settings.damageDisplayVisible =
                m_CurrentData.settings.damageDisplayVisible;
            data.settings.cameraShakeEnabled = m_CurrentData.settings.cameraShakeEnabled;
            data.settings.soundVolume = m_CurrentData.settings.soundVolume;
        }

        data.stageProgress = m_CurrentData.stageProgress;
        if (StageManager.HasInstance && StageManager.Instance.CurrentStageIndex >= 0)
        {
            var stageManager = StageManager.Instance;
            data.endingUnlocked |= stageManager.HasReachedFinalStage;
            data.stageProgress = new StageProgressSaveData
            {
                stageIndex = stageManager.CurrentStageIndex,
                killCount = stageManager.CurrentKillCount
            };
        }

        if (RunManager.HasInstance && RunManager.Instance.IsInitialized)
        {
            data.specialStageProgress.resolvedSpecialStageIds.AddRange(
                RunManager.Instance.ResolvedSpecialStageIds);
            data.specialStageProgress.pendingSpecialStageId =
                RunManager.Instance.PendingSpecialStageId;
        }
        else
        {
            data.specialStageProgress.resolvedSpecialStageIds.AddRange(
                m_CurrentData.specialStageProgress.resolvedSpecialStageIds);
            data.specialStageProgress.pendingSpecialStageId =
                m_CurrentData.specialStageProgress.pendingSpecialStageId;
        }

        if (m_AppliedAugmentManager != null)
            m_AppliedAugmentManager.CaptureLevels(data.augments.levels);
        else
            data.augments.levels.AddRange(m_CurrentData.augments.levels);

        return data;
    }

    static GameSaveData ReadData()
    {
        try
        {
            var json = File.ReadAllText(SaveFilePath);
            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"[SaveManager] Save load failed: {exception.Message}");
            return null;
        }
    }

    static bool WriteData(GameSaveData data)
    {
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"[SaveManager] Save write failed: {exception.Message}");
            return false;
        }
    }

#if UNITY_EDITOR
    public static bool ResetSaveFile()
    {
        return WriteData(CreateDefaultSave());
    }

    public static bool AddDNAToSaveFile(int amount)
    {
        var data = File.Exists(SaveFilePath) ? ReadData() : CreateDefaultSave();
        if (data == null)
            return false;

        data.currentDNA += amount;
        return WriteData(data);
    }
#endif

    void TryApplySkillTree()
    {
        if (!m_HasLoaded
            || m_SkillTreeApplied
            || m_SkillTreeManager == null
            || !m_SkillTreeManager.IsInitialized)
        {
            return;
        }

        m_IsApplyingData = true;
        if (SkillEffectSystem.HasInstance)
            SkillEffectSystem.Instance.ResetSkillEffects();

        m_SkillTreeManager.RestoreUnlockedNodes(
            m_CurrentData.skillTree.unlockedNodeGuids);
        m_SkillTreeApplied = true;
        m_IsApplyingData = false;
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshRuntimeEvents();
        if (!m_HasLoaded)
            return;

        m_IsApplyingData = true;
        ApplyLoadedDataToAvailableSystems();
        m_GameSettings?.Apply(m_CurrentData.settings);
        m_IsApplyingData = false;
        TryApplySkillTree();
    }

    void ApplyLoadedDataToAvailableSystems()
    {
        if (AugmentManager.Instance != null && m_AppliedAugmentManager != AugmentManager.Instance)
        {
            m_AppliedAugmentManager = AugmentManager.Instance;
            m_AppliedAugmentManager.RestoreLevels(m_CurrentData.augments.levels);
        }

        if (DNAWallet.HasInstance && m_AppliedWallet != DNAWallet.Instance)
        {
            m_AppliedWallet = DNAWallet.Instance;
            m_AppliedWallet.SetDNA(m_CurrentData.currentDNA);
        }

        if (m_PlayerStats == null || m_AppliedPlayerStats == m_PlayerStats)
            return;

        var modifiers = new List<StatModifier>();
        foreach (var savedModifier in m_CurrentData.player.persistentModifiers)
        {
            modifiers.Add(new StatModifier(
                savedModifier.sourceId,
                savedModifier.statType,
                savedModifier.operation,
                savedModifier.value));
        }

        m_AppliedPlayerStats = m_PlayerStats;
        m_PlayerStats.RestorePersistentModifiers(modifiers);
    }

    void RefreshRuntimeEvents()
    {
        var gameSettings = GameSettings.HasInstance
            ? GameSettings.Instance
            : null;
        if (m_GameSettings != gameSettings)
        {
            if (m_GameSettings != null)
            {
                m_GameSettings.OnCameraVisibleChanged -= HandleSettingChanged;
                m_GameSettings.OnDamageDisplayVisibleChanged -= HandleSettingChanged;
                m_GameSettings.OnCameraShakeEnabledChanged -= HandleSettingChanged;
            }

            m_GameSettings = gameSettings;
            if (m_GameSettings != null)
            {
                m_GameSettings.OnCameraVisibleChanged += HandleSettingChanged;
                m_GameSettings.OnDamageDisplayVisibleChanged += HandleSettingChanged;
                m_GameSettings.OnCameraShakeEnabledChanged += HandleSettingChanged;
            }
        }

        var playerStats = PlayerStats.HasInstance
            ? PlayerStats.Instance
            : null;
        if (m_PlayerStats != playerStats)
        {
            if (m_PlayerStats != null)
                m_PlayerStats.PersistentModifiersChanged -= HandlePersistentChanged;

            m_PlayerStats = playerStats;
            m_AppliedPlayerStats = null;
            if (m_PlayerStats != null)
                m_PlayerStats.PersistentModifiersChanged += HandlePersistentChanged;
        }

        var skillTreeManager = SkillTreeManager.HasInstance
            ? SkillTreeManager.Instance
            : null;
        if (m_SkillTreeManager != skillTreeManager)
        {
            if (m_SkillTreeManager != null)
            {
                m_SkillTreeManager.Initialized -= TryApplySkillTree;
                m_SkillTreeManager.OnNodeUnlocked -= HandleNodeUnlocked;
            }

            m_SkillTreeManager = skillTreeManager;
            m_SkillTreeApplied = false;
            if (m_SkillTreeManager != null)
            {
                m_SkillTreeManager.Initialized += TryApplySkillTree;
                m_SkillTreeManager.OnNodeUnlocked += HandleNodeUnlocked;
            }
        }

        var gameFlowManager = GameFlowManager.HasInstance
            ? GameFlowManager.Instance
            : null;
        if (m_GameFlowManager == gameFlowManager)
            return;

        if (m_GameFlowManager != null)
            m_GameFlowManager.OnGameOver -= Save;

        m_GameFlowManager = gameFlowManager;
        if (m_GameFlowManager != null)
            m_GameFlowManager.OnGameOver += Save;
    }

    void DetachRuntimeEvents()
    {
        if (m_GameSettings != null)
        {
            m_GameSettings.OnCameraVisibleChanged -= HandleSettingChanged;
            m_GameSettings.OnDamageDisplayVisibleChanged -= HandleSettingChanged;
            m_GameSettings.OnCameraShakeEnabledChanged -= HandleSettingChanged;
        }

        if (m_PlayerStats != null)
            m_PlayerStats.PersistentModifiersChanged -= HandlePersistentChanged;

        if (m_SkillTreeManager != null)
        {
            m_SkillTreeManager.Initialized -= TryApplySkillTree;
            m_SkillTreeManager.OnNodeUnlocked -= HandleNodeUnlocked;
        }

        if (m_GameFlowManager != null)
            m_GameFlowManager.OnGameOver -= Save;

        m_GameSettings = null;
        m_PlayerStats = null;
        m_SkillTreeManager = null;
        m_GameFlowManager = null;
    }

    void HandleSettingChanged(bool value)
    {
        Save();
    }

    void HandlePersistentChanged()
    {
        Save();
    }

    void HandleNodeUnlocked(SkillNodeData nodeData)
    {
        Save();
    }

    static void Normalize(GameSaveData data)
    {
        data.player ??= new PlayerSaveData();
        data.player.persistentModifiers ??= new List<PersistentStatModifierSaveData>();
        data.skillTree ??= new SkillTreeSaveData();
        data.skillTree.unlockedNodeGuids ??= new List<string>();
        data.settings ??= new SettingsSaveData();
        data.specialStageProgress ??= new SpecialStageProgressSaveData();
        data.specialStageProgress.resolvedSpecialStageIds ??= new List<string>();
        data.augments ??= new AugmentSaveData();
        data.augments.MigrateLegacyAugments();

        if (data.version < k_CurrentVersion)
        {
            data.hasStartedGame = data.currentDNA > 0
                || data.player.persistentModifiers.Count > 0
                || data.skillTree.unlockedNodeGuids.Count > 0
                || data.stageProgress.stageIndex > 0
                || data.stageProgress.killCount > 0
                || data.specialStageProgress.resolvedSpecialStageIds.Count > 0
                || !string.IsNullOrEmpty(data.specialStageProgress.pendingSpecialStageId)
                || data.augments.levels.Count > 0;
            data.version = k_CurrentVersion;
        }
    }
}
