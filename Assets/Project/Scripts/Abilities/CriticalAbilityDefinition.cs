using UnityEngine;

[CreateAssetMenu(
    fileName = "CriticalAbilityDefinition",
    menuName = "Skill Tree/Abilities/Critical Definition")]
public sealed class CriticalAbilityDefinition : ScriptableObject
{
    [SerializeField, Range(0f, 1f)] float baseChance = 0.05f;
    [SerializeField, Min(0f)] float baseDamageMultiplier = 2f;
    [SerializeField, Min(0f)] float baseBonusAttack;
    [SerializeField, Min(0f)] float baseBonusAttackDuration;
    [SerializeField, Range(0f, 1f)] float baseMark;
    [SerializeField, Min(0f)] float markDamageBonusRatio = 0.15f;
    [SerializeField, Min(0.1f)] float markDuration = 6f;
    [SerializeField] GameObject markVfxPrefab;

    public float BaseChance => baseChance;
    public float BaseDamageMultiplier => baseDamageMultiplier;
    public float BaseBonusAttack => baseBonusAttack;
    public float BaseBonusAttackDuration => baseBonusAttackDuration;
    public float BaseMark => baseMark;
    public float MarkDamageBonusRatio => markDamageBonusRatio;
    public float MarkDuration => markDuration;
    public GameObject MarkVfxPrefab => markVfxPrefab;
}
