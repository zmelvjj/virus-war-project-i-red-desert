using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InfectionAreaAugment : MonoBehaviour
{
    [Serializable]
    struct LevelSettings
    {
        [Min(0f)] public float radiusMultiplier;
        [Min(0f)] public float damageBonusRatio;
        public bool spreadOnKill;

        public LevelSettings(float radiusMultiplier, float damageBonusRatio, bool spreadOnKill)
        {
            this.radiusMultiplier = radiusMultiplier;
            this.damageBonusRatio = damageBonusRatio;
            this.spreadOnKill = spreadOnKill;
        }
    }

    [SerializeField] PlayerRangeController player;
    [SerializeField] MonsterSpawner arenaSpawner;
    [SerializeField] Transform areaVisual;
    [SerializeField] float groundOffset = 0.04f;
    [SerializeField, Range(0f, 1f)] float prepareThreshold = 0.65f;
    [SerializeField, Range(0f, 1f)] float releaseThreshold = 0.25f;
    [SerializeField, Min(0.1f)] float markDuration = 6f;
    [SerializeField] LevelSettings level1 = new(1f, 0.35f, false);
    [SerializeField] LevelSettings level2 = new(1.15f, 0.60f, false);
    [SerializeField] LevelSettings level3 = new(1.30f, 0.95f, true);

    GameFlowManager m_Flow;
    MonsterManager m_Monsters;
    bool m_Prepared;
    float m_MaxChargeRadius;
    int Level => AugmentManager.Instance?.GetLevel(AugmentType.InfectionArea) ?? 0;

    void Start()
    {
        m_Flow = GameFlowManager.Instance;
        m_Monsters = MonsterManager.Instance;
        m_Flow.OnGameFlowStateChanged += HandleStateChanged;
        m_Flow.OnRunRestarted += ResetRun;
        m_Monsters.MonsterKilled += HandleMonsterKilled;
        ClearCharge();
    }

    void OnDisable() => ResetRun();

    void OnDestroy()
    {
        if (m_Flow != null)
        {
            m_Flow.OnGameFlowStateChanged -= HandleStateChanged;
            m_Flow.OnRunRestarted -= ResetRun;
        }

        if (m_Monsters != null)
            m_Monsters.MonsterKilled -= HandleMonsterKilled;
    }

    void Update()
    {
        var level = Level;
        if (level == 0 || !GameFlowManager.IsCombatActive)
        {
            if (m_Prepared && !GameFlowManager.IsPaused)
                ClearCharge();
            return;
        }

        var tracker = MouthOpenTracker.Instance;
        if (tracker == null || !tracker.HasFace)
        {
            if (m_Prepared)
                ClearCharge();
            return;
        }

        var mouthOpen = tracker.MouthOpen;
        if (!m_Prepared && mouthOpen < prepareThreshold)
            return;

        m_Prepared = true;
        var settings = level == 3 ? level3 : level == 2 ? level2 : level1;
        var arenaRadius = RunManager.IsNormalRun
            ? arenaSpawner.Range
            : SpecialStageManager.Instance.SpawnRadius;
        var radius = arenaRadius * settings.radiusMultiplier * Mathf.InverseLerp(prepareThreshold, 1f, mouthOpen);
        m_MaxChargeRadius = Mathf.Max(m_MaxChargeRadius, radius);

        if (mouthOpen <= releaseThreshold)
        {
            if (m_MaxChargeRadius > 0f)
                ApplyArea(m_MaxChargeRadius, settings.damageBonusRatio);
            ClearCharge();
            return;
        }

        if (areaVisual != null)
        {
            var center = player.transform.position;
            center.y = arenaSpawner.transform.position.y + groundOffset;
            areaVisual.position = center;
            var scale = areaVisual.localScale;
            scale.x = scale.z = radius * 2f;
            areaVisual.localScale = scale;
            areaVisual.gameObject.SetActive(radius > 0f);
        }
    }

    void ApplyArea(float radius, float damageBonus)
    {
        var center = player.transform.position;
        var radiusSquared = radius * radius;
        foreach (var monster in m_Monsters.Monsters)
        {
            if (monster == null || monster.IsDead || monster.CurrentHp <= 0)
                continue;

            var delta = monster.transform.position - center;
            delta.y = 0f;
            if (delta.sqrMagnitude <= radiusSquared)
                monster.ApplyInfectionMark(damageBonus, markDuration);
        }
    }

    void HandleMonsterKilled(MonsterEntity dead)
    {
        if (!isActiveAndEnabled || Level != 3 || !level3.spreadOnKill
            || !GameFlowManager.IsCombatActive || !dead.HasInfectionMark)
        {
            return;
        }

        MonsterEntity nearest = null;
        var nearestDistance = float.PositiveInfinity;
        var deathPosition = dead.transform.position;
        foreach (var monster in m_Monsters.Monsters)
        {
            if (monster == null || monster == dead || monster.IsDead || monster.CurrentHp <= 0)
                continue;

            var delta = monster.transform.position - deathPosition;
            delta.y = 0f;
            if (delta.sqrMagnitude < nearestDistance)
            {
                nearest = monster;
                nearestDistance = delta.sqrMagnitude;
            }
        }

        if (nearest != null)
            nearest.ApplyInfectionMark(level3.damageBonusRatio, markDuration);
    }

    void ClearCharge()
    {
        m_Prepared = false;
        m_MaxChargeRadius = 0f;
        if (areaVisual != null)
            areaVisual.gameObject.SetActive(false);
    }

    void HandleStateChanged(GameFlowState state)
    {
        if (state != GameFlowState.MainGame)
            ResetRun();
    }

    void ResetRun()
    {
        ClearCharge();
        if (m_Monsters == null)
            return;

        foreach (var monster in m_Monsters.Monsters)
        {
            if (monster != null)
                monster.ClearInfectionMark();
        }
    }
}
