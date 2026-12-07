using UnityEngine;

public sealed class ShiningVaccineAbility
{
    const float k_BaseDNAMultiplier = 1.7f;

    readonly GameObject m_VfxPrefab;
    readonly AbilityModifierCollection m_Modifiers = new();

    public ShiningVaccineAbility(GameObject vfxPrefab)
    {
        m_VfxPrefab = vfxPrefab;
    }

    public void AddModifier(AbilityModifier modifier)
    {
        m_Modifiers.Add(modifier);
    }

    internal void TryShineOnSpawn(MonsterEntity monster)
    {
        if (!monster.IsShining && Roll(AbilityProperty.Chance))
            monster.ApplyShining(m_VfxPrefab);
    }

    internal float ResolveKill(MonsterEntity monster)
    {
        if (Roll(AbilityProperty.SpreadChance) && MonsterManager.HasInstance)
            SpreadToNearest(monster);

        if (!Roll(AbilityProperty.ExtraDNAChance))
            return k_BaseDNAMultiplier;

        var directMultiplier = m_Modifiers.GetSetValue(AbilityProperty.ExtraDNAMultiplier, 0f)
            + m_Modifiers.Sum(AbilityProperty.ExtraDNAMultiplier, SkillModifierOperation.Flat);
        var bonusPercent = m_Modifiers.Sum(AbilityProperty.ExtraDNAMultiplier, SkillModifierOperation.Percent);
        return k_BaseDNAMultiplier * (directMultiplier > 0f ? directMultiplier : 1f)
            * Mathf.Max(0f, 1f + bonusPercent / 100f);
    }

    void SpreadToNearest(MonsterEntity source)
    {
        MonsterEntity nearest = null;
        var closestDistance = float.PositiveInfinity;
        foreach (var monster in MonsterManager.Instance.Monsters)
        {
            if (monster == null || monster == source || monster.IsDead
                || monster.CurrentHp <= 0 || monster.IsShining)
            {
                continue;
            }

            var distance = (monster.transform.position - source.transform.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearest = monster;
            }
        }

        if (nearest != null)
            nearest.ApplyShining(m_VfxPrefab);
    }

    bool Roll(AbilityProperty property)
    {
        var chance = Mathf.Clamp01(m_Modifiers.CalculateChance(property, 0f));
        return chance >= 1f || (chance > 0f && Random.value < chance);
    }
}
