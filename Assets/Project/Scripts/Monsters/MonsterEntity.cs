using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterEntity : MonoBehaviour
{
    [SerializeField] Transform damagePopupPoint;
    [SerializeField, Min(0f)] float fallbackDamagePopupHeight = 2f;

    public MonsterDefinition Definition { get; private set; }
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public MonsterMovementType MovementType { get; private set; }
    public bool IsDead => m_IsDead;
    public bool IsShining { get; private set; }
    public Vector3 DamagePopupPosition => damagePopupPoint != null
        ? damagePopupPoint.position
        : transform.position + Vector3.up * fallbackDamagePopupHeight;

    Renderer[] m_Renderers;
    Material[][] m_OriginalMaterials;
    MaterialPropertyBlock m_HitPropertyBlock;
    Coroutine m_HitFlash;
    Animator m_Animator;
    MonsterNavMeshMovement m_NavMeshMovement;
    SplitMonsterTrait m_SplitTrait;
    bool m_IsDead;
    bool m_WaitingForSplitAnimation;
    bool m_PromotedSplitChild;
    float m_RewardMultiplier;
    (float Flat, float Multiplier) m_ConditionalDNAReward;
    GameObject m_ShiningVfx;
    float m_CriticalMarkUntil;
    float m_CriticalMarkBonus;
    PooledParticleVfx m_CriticalMarkVfx;
    Coroutine m_CriticalMarkVfxRoutine;
    float m_InfectionMarkUntil;
    float m_InfectionMarkBonus;
    readonly List<IMonsterDeathHandler> m_DeathHandlers = new();
    readonly List<IMonsterBasicAttackDamageModifier> m_DamageModifiers = new();
    readonly List<IMonsterDamageTakenHandler> m_DamageTakenHandlers = new();

    public bool HasInfectionMark => GameFlowManager.CombatTime < m_InfectionMarkUntil;
    bool HasCriticalMark => GameFlowManager.CombatTime < m_CriticalMarkUntil;
    internal bool CanPromoteSplitChildren => !m_IsDead || m_WaitingForSplitAnimation;
    internal float RewardMultiplier => m_RewardMultiplier;

    internal void ApplyShining(GameObject vfxPrefab)
    {
        if (IsShining)
            return;

        IsShining = true;
        if (vfxPrefab != null)
            m_ShiningVfx = Instantiate(vfxPrefab, transform, false);
    }

    void ClearShining()
    {
        IsShining = false;
        if (m_ShiningVfx != null)
        {
            m_ShiningVfx.SetActive(false);
            Destroy(m_ShiningVfx);
            m_ShiningVfx = null;
        }
    }

    public void ApplyInfectionMark(float bonusRatio, float duration)
    {
        if (!HasInfectionMark)
            m_InfectionMarkBonus = bonusRatio;
        m_InfectionMarkUntil = GameFlowManager.CombatTime + duration;
    }

    public void ClearInfectionMark()
    {
        m_InfectionMarkUntil = 0f;
        m_InfectionMarkBonus = 0f;
    }

    public void ApplyCriticalMark(float bonusRatio, float duration, GameObject vfxPrefab = null)
    {
        m_CriticalMarkBonus = bonusRatio;
        m_CriticalMarkUntil = GameFlowManager.CombatTime + duration;

        if (HasCriticalMark && vfxPrefab != null && m_CriticalMarkVfx == null
            && ParticleVfxPoolManager.HasInstance)
        {
            m_CriticalMarkVfx = ParticleVfxPoolManager.Instance.PlayPersistent(vfxPrefab, transform);
            m_CriticalMarkVfxRoutine = StartCoroutine(WaitForCriticalMarkEnd());
        }
    }

    IEnumerator WaitForCriticalMarkEnd()
    {
        while (HasCriticalMark)
            yield return null;

        m_CriticalMarkVfxRoutine = null;
        ClearCriticalMarkVfx();
    }

    void ClearCriticalMarkVfx()
    {
        if (m_CriticalMarkVfxRoutine != null)
        {
            StopCoroutine(m_CriticalMarkVfxRoutine);
            m_CriticalMarkVfxRoutine = null;
        }

        if (m_CriticalMarkVfx != null)
            m_CriticalMarkVfx.Release();

        m_CriticalMarkVfx = null;
    }

    void ClearDamageMarks()
    {
        ClearInfectionMark();
        m_CriticalMarkUntil = 0f;
        m_CriticalMarkBonus = 0f;
        ClearCriticalMarkVfx();
    }

    public void Initialize(
        MonsterDefinition definition,
        int hp,
        MonsterMovementType movementType,
        float rewardMultiplier,
        bool promotedSplitChild = false)
    {
        Definition = definition;
        MaxHp = hp;
        CurrentHp = hp;
        m_IsDead = false;
        m_WaitingForSplitAnimation = false;
        m_PromotedSplitChild = promotedSplitChild;
        ClearDamageMarks();
        ClearShining();
        MovementType = movementType;
        m_RewardMultiplier = rewardMultiplier;
        CacheMaterials();
        m_Animator = GetComponent<Animator>();
        m_NavMeshMovement = GetComponent<MonsterNavMeshMovement>();
    }

    public void CacheTraits()
    {
        m_SplitTrait = GetComponent<SplitMonsterTrait>();
        m_DeathHandlers.Clear();
        m_DamageModifiers.Clear();
        m_DamageTakenHandlers.Clear();

        var behaviours = GetComponents<MonoBehaviour>();
        foreach (var behaviour in behaviours)
        {
            if (behaviour is IMonsterDeathHandler deathHandler)
                m_DeathHandlers.Add(deathHandler);
            if (behaviour is IMonsterBasicAttackDamageModifier damageModifier)
                m_DamageModifiers.Add(damageModifier);
            if (behaviour is IMonsterDamageTakenHandler damageTakenHandler)
                m_DamageTakenHandlers.Add(damageTakenHandler);
        }
    }

    public int ApplyBasicAttackTraitDamage(
        float baseDamage,
        float mouthOpenDecrease,
        float mouthOpenDifference,
        int currentDamage)
    {
        var bonusDamage = 0f;
        foreach (var modifier in m_DamageModifiers)
        {
            bonusDamage += modifier.GetBonusDamage(
                baseDamage,
                mouthOpenDecrease,
                mouthOpenDifference);
        }

        return currentDamage + Mathf.RoundToInt(bonusDamage);
    }

    public void Kill(MonsterDeathCause cause)
    {
        if (m_IsDead)
            return;

        CurrentHp = 0;
        Die(cause);
    }

    internal void RetireForSplit()
    {
        CurrentHp = 0;
        m_IsDead = true;
        m_WaitingForSplitAnimation = false;
        if (m_NavMeshMovement != null)
            m_NavMeshMovement.enabled = false;
        if (m_HitFlash != null)
        {
            StopCoroutine(m_HitFlash);
            RestoreOriginalMaterials();
            m_HitFlash = null;
        }
        ClearDamageMarks();
        ClearShining();
    }

    public int TakeDamage(int damage)
    {
        return TakeDamage(damage, null);
    }

    public int TakeDamage(int damage, Material hitMaterial)
    {
        return TakeDamage(damage, hitMaterial, null);
    }

    public int TakeDamage(
        int damage,
        Material hitMaterial,
        Color? hitColor)
    {
        if (m_IsDead)
            return 0;

        var receivedBonus = (HasInfectionMark ? m_InfectionMarkBonus : 0f)
            + (HasCriticalMark ? m_CriticalMarkBonus : 0f);
        if (receivedBonus > 0f)
            damage = Mathf.RoundToInt(damage * (1f + receivedBonus));

        CurrentHp = Mathf.Max(0, CurrentHp - damage);
        if (damage > 0)
            GameSoundPlayer.Request(GameSound.MonsterHit);

        if (m_Animator != null)
            m_Animator.SetInteger("HP_Ratio", (int)((float)CurrentHp / MaxHp * 100));
        if (CurrentHp <= 0)
        {
            Die(MonsterDeathCause.Damage);
            return damage;
        }

        if (damage > 0)
        {
            foreach (var handler in m_DamageTakenHandlers)
                handler.OnDamageTaken(damage);
        }

        if (hitMaterial != null)
        {
            if (m_HitFlash != null)
                StopCoroutine(m_HitFlash);

            m_HitFlash = StartCoroutine(FlashMaterial(hitMaterial, hitColor));
        }

        return damage;
    }

    void Die(MonsterDeathCause cause)
    {
        m_IsDead = true;
        GameSoundPlayer.Request(GameSound.MonsterDeath);
        if (m_Animator != null)
            m_Animator.SetInteger("HP_Ratio", 0);
        if (m_NavMeshMovement != null)
            m_NavMeshMovement.enabled = false;

        var wasKilled = cause == MonsterDeathCause.Damage;
        if (wasKilled)
        {
            m_ConditionalDNAReward = SkillEffectSystem.HasInstance
                ? SkillEffectSystem.Instance.CaptureConditionalDNAReward()
                : (0f, 1f);
            if (IsShining && AbilityManager.HasInstance)
                m_ConditionalDNAReward.Multiplier *= AbilityManager.Instance.ResolveShiningKill(this);

            if (MonsterManager.HasInstance)
                MonsterManager.Instance.NotifyMonsterKilled(this);
        }
        ClearShining();

        foreach (var handler in m_DeathHandlers)
            handler.OnMonsterDied(cause);

        m_WaitingForSplitAnimation = wasKilled && m_Animator != null
            && m_SplitTrait != null && m_SplitTrait.HasSplitChildren;
        if (!m_WaitingForSplitAnimation)
            FinishDeath(wasKilled);

        ClearDamageMarks();
        // 기본 몬스터 정리는 기존 사망 애니메이션에 맡긴다.
        if (m_PromotedSplitChild && m_Animator == null)
            Destroy(gameObject);
    }

    void FinishDeath(bool awardDNA)
    {
        if (awardDNA && DNADropSystem.HasInstance)
        {
            var rewardDNA = Random.Range(
                Definition.MinimumRewardDNA,
                Definition.MaximumRewardDNA + 1);
            rewardDNA = Mathf.FloorToInt(rewardDNA * m_RewardMultiplier);
            DNADropSystem.Instance.Drop(
                rewardDNA, transform.position, m_ConditionalDNAReward.Flat, m_ConditionalDNAReward.Multiplier);
        }

        if (MonsterManager.HasInstance)
            MonsterManager.Instance.NotifyMonsterDied(this);
    }

    void CacheMaterials()
    {
        m_Renderers = GetComponentsInChildren<Renderer>();
        m_OriginalMaterials = new Material[m_Renderers.Length][];

        for (var i = 0; i < m_Renderers.Length; i++)
            m_OriginalMaterials[i] = m_Renderers[i].sharedMaterials;
    }

    IEnumerator FlashMaterial(Material hitMaterial, Color? hitColor)
    {
        if (hitColor.HasValue)
        {
            m_HitPropertyBlock ??= new MaterialPropertyBlock();
            m_HitPropertyBlock.Clear();
            m_HitPropertyBlock.SetColor("_BaseColor", hitColor.Value);
            m_HitPropertyBlock.SetColor("_Color", hitColor.Value);
        }

        for (var i = 0; i < m_Renderers.Length; i++)
        {
            var materials = new Material[m_OriginalMaterials[i].Length];
            for (var j = 0; j < materials.Length; j++)
                materials[j] = hitMaterial;

            m_Renderers[i].sharedMaterials = materials;
            m_Renderers[i].SetPropertyBlock(null);

            if (hitColor.HasValue)
                m_Renderers[i].SetPropertyBlock(m_HitPropertyBlock);
        }

        yield return new WaitForSeconds(0.2f);

        RestoreOriginalMaterials();
        m_HitFlash = null;
    }

    void RestoreOriginalMaterials()
    {
        for (var i = 0; i < m_Renderers.Length; i++)
        {
            m_Renderers[i].sharedMaterials = m_OriginalMaterials[i];
            m_Renderers[i].SetPropertyBlock(null);
        }
    }

    void OnDisable()
    {
        ClearDamageMarks();
        ClearShining();
    }

    void OnDestroy()
    {
        if (!MonsterManager.HasInstance)
            return;

        var manager = MonsterManager.Instance;
        if (m_WaitingForSplitAnimation && GameFlowManager.IsMainGameState && manager.IsRegistered(this))
            FinishDeath(true);

        manager.Unregister(this);
    }
}
