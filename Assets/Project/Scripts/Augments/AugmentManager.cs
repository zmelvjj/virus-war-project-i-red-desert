using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AugmentManager : MonoBehaviour
{
    [SerializeField] List<AugmentDefinition> definitions = new();

    public const int MaxLevel = 3;
    readonly Dictionary<AugmentType, int> m_Levels = new();

    public static AugmentManager Instance { get; private set; }

    public event Action<AugmentType, int> OnLevelChanged;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool HasAcquired(AugmentType type)
    {
        return GetLevel(type) > 0;
    }

    public int GetLevel(AugmentType type)
    {
        return m_Levels.TryGetValue(type, out var level) ? level : 0;
    }

    public void GetAvailableAugments(List<AugmentDefinition> output)
    {
        output.Clear();
        foreach (var definition in definitions)
        {
            if (definition != null && GetLevel(definition.AugmentType) < MaxLevel
                && !output.Exists(candidate => candidate.AugmentType == definition.AugmentType))
            {
                output.Add(definition);
            }
        }
    }

    public bool TryAcquire(AugmentType type)
    {
        var level = GetLevel(type);
        if (!SaveManager.HasInstance
            || level >= MaxLevel
            || !definitions.Exists(definition => definition != null && definition.AugmentType == type))
        {
            return false;
        }

        m_Levels[type] = level + 1;
        if (!SaveManager.Instance.TrySave())
        {
            if (level == 0)
                m_Levels.Remove(type);
            else
                m_Levels[type] = level;
            return false;
        }

        OnLevelChanged?.Invoke(type, level + 1);
        return true;
    }

    public void RestoreLevels(IEnumerable<AugmentLevelSaveData> levels)
    {
        m_Levels.Clear();
        foreach (var entry in levels)
            m_Levels[entry.augmentType] = Mathf.Clamp(entry.level, 0, MaxLevel);
    }

    public void CaptureLevels(List<AugmentLevelSaveData> output)
    {
        foreach (var pair in m_Levels)
        {
            if (pair.Value > 0)
                output.Add(new AugmentLevelSaveData { augmentType = pair.Key, level = pair.Value });
        }
    }
}
