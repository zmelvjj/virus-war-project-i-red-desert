public enum SkillEffectType
{
    StatModifier,
    AbilityUnlock,
    AbilityModifier,
    OtherUpgrade,
    OtherAbilityUnlock
}

public enum PlayerStatType
{
    Damage,
    AttackSpeed,
    MaxStamina,
    StaminaDrainReduction
}

public enum OtherUpgradeProperty
{
    KillStaminaRecoveryChance,
    KillStaminaRecoveryAmount,
    DamagePer20StaminaConsumed,
    LowStaminaDamage,
    DNAGain,
    DamagePerLivingAgent,
    AttackSpeedPer20StaminaConsumed,
    LowStaminaDNAGain
}

public enum OtherAbilityType
{
    DNAPer10Kills,
    DamagePerKill,
    MultiTargetDamage,
    IgniteStacking, // Legacy node data
    DNAPerStage
}

public enum SkillModifierOperation
{
    Flat,
    Percent,
    Set
}

public enum AbilityType
{
    Lightning,
    Ignite,
    Critical,
    Shockwave,
    Combo,
    ShiningVaccine
}

public enum AbilityProperty
{
    Chance,
    Range,
    Damage,
    Duration,
    SpreadChance,
    SpreadRange,
    BonusAttack,
    BonusAttackDuration,
    Mark,
    BonusDamage,
    AngleReduction,
    ExtraDNAChance,
    ExtraDNAMultiplier,
    IgniteExtraStacks
}

public enum SkillUnlockState
{
    Locked,
    Unlockable,
    Unlocked
}

public enum SkillNodeState
{
    Locked,
    Closed,
    Open,
    Unlocked
}

public enum SkillNodeInfoState
{
    Locked,
    Open
}

public enum SkillNodeAnchor
{
    Top,
    Right,
    Bottom,
    Left
}

public enum SkillConnectionRoutingMode
{
    Auto,
    Manual
}
