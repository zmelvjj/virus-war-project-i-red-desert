using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public sealed class SplitMonsterTrait : MonoBehaviour, IMonsterTrait
{
    const float k_ChildRatio = 0.5f;

    MonsterEntity m_Entity;
    MonsterTraitBuildContext m_Context;
    NavMeshAgent m_SourceAgent;

    internal bool HasSplitChildren =>
        m_Entity != null && TryGetComponent<SplitChildReferences>(out var children)
        && AreSplitChildren(children.First, children.Second);

    public void Initialize(MonsterEntity entity, MonsterTraitBuildContext context)
    {
        m_Entity = entity;
        m_Context = context;
        if (TryGetComponent<MonsterNavMeshMovement>(out var movement))
            m_SourceAgent = movement.Agent;
    }

    public void PromoteSplitChildren()
    {
        if (m_Entity == null)
            return;

        if (!TryGetComponent<SplitChildReferences>(out var children))
        {
            Debug.LogWarning("[SplitMonsterTrait] Split requires a SplitChildReferences component.", this);
            return;
        }

        if (!m_Entity.CanPromoteSplitChildren || !GameFlowManager.IsCombatActive)
            return;

        if (!AreSplitChildren(children.First, children.Second))
        {
            Debug.LogWarning("[SplitMonsterTrait] Assign two separate children in SplitChildReferences.", this);
            return;
        }

        PromoteChildren(children.First, children.Second);
    }

    void PromoteChildren(GameObject first, GameObject second)
    {
        var parent = transform.parent;
        var specialStageMonster = GetComponent<SpecialStageMonster>();
        var builder = MonsterFactory.Instance
            .Create(m_Entity.Definition)
            .Within(m_Context.MovementCenter, m_Context.MovementRange)
            .WithHp(Mathf.Max(1, Mathf.CeilToInt(m_Entity.MaxHp * k_ChildRatio)))
            .WithRewardMultiplier(m_Entity.RewardMultiplier * k_ChildRatio)
            .WithoutTrait(MonsterTraitType.Split);

        m_Entity.RetireForSplit();
        Promote(first);
        Promote(second);
        MonsterManager.Instance.NotifyMonsterDied(m_Entity);

        void Promote(GameObject child)
        {
            child.transform.SetParent(parent, true);
            var entity = builder.BuildSplitChild(child, m_SourceAgent, k_ChildRatio);
            if (specialStageMonster != null && SpecialStageManager.HasInstance)
            {
                SpecialStageManager.Instance.RegisterSpawnedMonster(
                    entity,
                    specialStageMonster.SpecialStageId);
            }
        }
    }

    bool AreSplitChildren(GameObject first, GameObject second)
    {
        return first != null && second != null && first != second
            && first.transform != transform && second.transform != transform
            && first.transform.IsChildOf(transform) && second.transform.IsChildOf(transform)
            && !first.transform.IsChildOf(second.transform)
            && !second.transform.IsChildOf(first.transform);
    }
}
