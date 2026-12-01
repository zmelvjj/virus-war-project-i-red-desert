using System;
using UnityEngine;
using Random = UnityEngine.Random;

[DisallowMultipleComponent]
public sealed class MouthPatternAugment : MonoBehaviour
{
    const string k_DamageSource = "Augment.MouthPattern";

    [Serializable]
    struct LevelSettings
    {
        [Range(1, 5)] public int length;
        [Min(0.1f)] public float timeLimit;
        [Min(0f)] public float damagePercent;

        public LevelSettings(int length, float timeLimit, float damagePercent)
        {
            this.length = length;
            this.timeLimit = timeLimit;
            this.damagePercent = damagePercent;
        }
    }

    [SerializeField] MouthPatternUI patternUI;
    [SerializeField, Min(0.1f)] float patternInterval = 9f;
    [SerializeField, Min(0.01f)] float holdDuration = 0.15f;
    [SerializeField, Min(0.1f)] float buffDuration = 8f;
    [SerializeField] Vector2 smallRange = new(0.15f, 0.35f);
    [SerializeField] Vector2 mediumRange = new(0.45f, 0.65f);
    [SerializeField] Vector2 largeRange = new(0.75f, 1f);
    [SerializeField] LevelSettings level1 = new(3, 3.6f, 70f);
    [SerializeField] LevelSettings level2 = new(4, 4.8f, 110f);
    [SerializeField] LevelSettings level3 = new(5, 6f, 160f);

    readonly int[] m_Pattern = new int[5];
    GameFlowManager m_Flow;
    int m_Count;
    int m_CurrentIndex;
    float m_Hold;
    float m_NextPatternTime;
    float m_Deadline;
    float m_TimeLimit;
    float m_BuffUntil;

    void Start()
    {
        m_Flow = GameFlowManager.Instance;
        m_Flow.OnGameFlowStateChanged += HandleStateChanged;
        m_Flow.OnRunRestarted += ResetRun;
        ResetRun();
    }

    void OnDisable() => ResetRun();

    void OnDestroy()
    {
        if (m_Flow != null)
        {
            m_Flow.OnGameFlowStateChanged -= HandleStateChanged;
            m_Flow.OnRunRestarted -= ResetRun;
        }
    }

    void Update()
    {
        if (!GameFlowManager.IsCombatActive)
        {
            if (m_Count > 0 && !GameFlowManager.IsPaused)
                EndPattern();
            return;
        }

        var level = AugmentManager.Instance?.GetLevel(AugmentType.MouthPattern) ?? 0;
        if (level == 0)
            return;

        var now = GameFlowManager.CombatTime;
        if (m_BuffUntil > 0f && now >= m_BuffUntil)
            RemoveBuff();

        var settings = level == 3 ? level3 : level == 2 ? level2 : level1;
        if (now >= m_NextPatternTime)
        {
            m_NextPatternTime = now + patternInterval;
            StartPattern(settings, now);
        }

        if (m_Count == 0)
            return;

        var remaining = m_Deadline - now;
        if (remaining <= 0f)
        {
            EndPattern();
            return;
        }

        if (patternUI != null)
            patternUI.SetRemaining(remaining, m_TimeLimit);

        var tracker = MouthOpenTracker.Instance;
        var state = m_Pattern[m_CurrentIndex];
        var range = state == 0 ? smallRange : state == 1 ? mediumRange : largeRange;
        if (tracker == null || !tracker.HasFace || tracker.MouthOpen < range.x || tracker.MouthOpen > range.y)
        {
            m_Hold = 0f;
            return;
        }

        m_Hold += Time.deltaTime;
        if (m_Hold < holdDuration)
            return;

        m_Hold = 0f;
        m_CurrentIndex++;
        if (m_CurrentIndex == m_Count)
        {
            EndPattern();
            RemoveBuff();
            PlayerStats.Instance.AddModifier(new StatModifier(
                k_DamageSource, PlayerStatType.Damage, SkillModifierOperation.Percent, settings.damagePercent));
            m_BuffUntil = now + buffDuration;
        }
        else if (patternUI != null)
        {
            patternUI.SetProgress(m_CurrentIndex);
        }
    }

    void StartPattern(LevelSettings settings, float now)
    {
        m_Count = settings.length;
        m_CurrentIndex = 0;
        m_Hold = 0f;
        m_TimeLimit = settings.timeLimit;
        m_Deadline = now + m_TimeLimit;
        m_Pattern[0] = Random.Range(0, 3);
        for (var i = 1; i < m_Count; i++)
            m_Pattern[i] = (m_Pattern[i - 1] + Random.Range(1, 3)) % 3;

        if (patternUI != null)
            patternUI.Show(m_Pattern, m_Count, m_TimeLimit);
    }

    void EndPattern()
    {
        m_Count = 0;
        m_CurrentIndex = 0;
        m_Hold = 0f;
        if (patternUI != null)
            patternUI.gameObject.SetActive(false);
    }

    void RemoveBuff()
    {
        if (m_BuffUntil > 0f && PlayerStats.HasInstance)
            PlayerStats.Instance.RemoveModifiersFromSource(k_DamageSource);
        m_BuffUntil = 0f;
    }

    void HandleStateChanged(GameFlowState state)
    {
        if (state != GameFlowState.MainGame)
            ResetRun();
    }

    void ResetRun()
    {
        EndPattern();
        RemoveBuff();
        m_NextPatternTime = patternInterval;
    }
}
