using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class MonsterBuilder
{
    readonly MonsterDefinition m_Definition;
    Vector3 m_Position;
    Vector3 m_MovementCenter;
    float m_MovementRange;
    int m_Hp;
    float m_RewardMultiplier = 1f;
    readonly HashSet<MonsterTraitType> m_ExcludedTraits = new();

    public MonsterBuilder(MonsterDefinition definition)
    {
        m_Definition = definition;
        m_Hp = definition.BaseHp;
    }

    public MonsterBuilder At(Vector3 position)
    {
        m_Position = position;
        return this;
    }

    public MonsterBuilder WithHp(int hp)
    {
        m_Hp = hp;
        return this;
    }

    public MonsterBuilder WithRewardMultiplier(float multiplier)
    {
        m_RewardMultiplier = multiplier;
        return this;
    }

    public MonsterBuilder WithoutTrait(MonsterTraitType trait)
    {
        m_ExcludedTraits.Add(trait);
        return this;
    }

    public MonsterBuilder Within(Vector3 center, float range)
    {
        m_MovementCenter = center;
        m_MovementRange = range;
        return this;
    }

    public MonsterEntity Build()
    {
        var instance = Object.Instantiate(m_Definition.ModelPrefab, m_Position, Quaternion.identity);
        instance.name = m_Definition.MonsterName;
        instance.transform.localScale = Vector3.Scale(
            instance.transform.localScale,
            m_Definition.ScaleCorrection);

        PlaceOnGround(instance, m_Position.y);
        return InitializeInstance(instance, false);
    }

    internal MonsterEntity BuildSplitChild(GameObject instance, NavMeshAgent sourceAgent, float sizeRatio)
    {
        if (sourceAgent != null && instance.GetComponentInChildren<NavMeshAgent>(true) == null)
        {
            instance.SetActive(false);
            var agent = instance.AddComponent<NavMeshAgent>();
            agent.agentTypeID = sourceAgent.agentTypeID;
            agent.areaMask = sourceAgent.areaMask;
            agent.acceleration = sourceAgent.acceleration;
            agent.stoppingDistance = sourceAgent.stoppingDistance;
            agent.radius = sourceAgent.radius * sizeRatio;
            agent.height = sourceAgent.height * sizeRatio;
            agent.baseOffset = sourceAgent.baseOffset * sizeRatio;
            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }

        instance.SetActive(true);
        AddSplitChildHitCollider(instance);
        return InitializeInstance(instance, true);
    }

    MonsterEntity InitializeInstance(GameObject instance, bool promotedSplitChild)
    {
        var entity = instance.GetComponent<MonsterEntity>();
        if (entity == null)
            entity = instance.AddComponent<MonsterEntity>();

        var movementType = ConfigureMovement(instance, promotedSplitChild);
        entity.Initialize(m_Definition, m_Hp, movementType, m_RewardMultiplier, promotedSplitChild);
        ConfigureTraits(instance, entity);
        entity.CacheTraits();
        MonsterManager.Instance.Register(entity);

        return entity;
    }

    static void AddSplitChildHitCollider(GameObject instance)
    {
        foreach (var collider in instance.GetComponentsInChildren<Collider>())
        {
            if (collider.enabled)
                return;
        }

        Bounds? bounds = null;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
        {
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                continue;

            var combined = bounds ?? renderer.bounds;
            combined.Encapsulate(renderer.bounds);
            bounds = combined;
        }

        if (!bounds.HasValue)
            return;

        var hitBounds = bounds.Value;
        var scale = instance.transform.lossyScale;
        var maxScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        if (maxScale <= 0f)
            return;

        var hitCollider = instance.AddComponent<SphereCollider>();
        hitCollider.center = instance.transform.InverseTransformPoint(hitBounds.center);
        hitCollider.radius = Mathf.Max(hitBounds.extents.x, hitBounds.extents.y, hitBounds.extents.z) / maxScale;
        hitCollider.isTrigger = true;
    }

    void ConfigureTraits(GameObject instance, MonsterEntity entity)
    {
        var configuredTraits = new HashSet<MonsterTraitType>();
        var context = new MonsterTraitBuildContext(
            m_MovementCenter,
            m_MovementRange);

        foreach (var traitType in m_Definition.Traits)
        {
            if (m_ExcludedTraits.Contains(traitType)
                || !configuredTraits.Add(traitType))
            {
                continue;
            }

            IMonsterTrait trait = traitType switch
            {
                MonsterTraitType.StaminaDrop => instance.AddComponent<StaminaDropMonsterTrait>(),
                MonsterTraitType.PursedMouthDamage => instance.AddComponent<PursedMouthDamageMonsterTrait>(),
                MonsterTraitType.Split => instance.GetComponent<SplitMonsterTrait>()
                    ?? instance.AddComponent<SplitMonsterTrait>(),
                MonsterTraitType.MouthDeltaDamage => instance.AddComponent<MouthDeltaDamageMonsterTrait>(),
                MonsterTraitType.Antibiotic => instance.AddComponent<AntibioticMonsterTrait>(),
                MonsterTraitType.HitSpeedBoost => instance.AddComponent<HitSpeedBoostMonsterTrait>(),
                _ => null
            };

            trait?.Initialize(entity, context);
        }
    }

    MonsterMovementType ConfigureMovement(GameObject instance, bool promotedSplitChild)
    {
        if (m_Definition.MovementType != MonsterMovementType.NavMesh)
            return MonsterMovementType.Waiting;

        var agents = instance.GetComponentsInChildren<NavMeshAgent>();
        if (agents.Length == 0)
        {
            Debug.LogWarning($"[MonsterBuilder] '{m_Definition.MonsterName}' has no NavMeshAgent. Movement changed to Waiting.", instance);
            return MonsterMovementType.Waiting;
        }

        var agent = instance.GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = agents[0];

        for (var i = 0; i < agents.Length; i++)
        {
            if (agents[i] != agent)
                agents[i].enabled = false;
        }

        agent.speed = m_Definition.NavMeshSpeed;
        agent.angularSpeed = m_Definition.NavMeshAngularSpeed;
        agent.obstacleAvoidanceType = m_Definition.NavMeshAvoidanceQuality;
        agent.avoidancePriority = m_Definition.NavMeshAvoidancePriority;
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        if (promotedSplitChild)
            agent.enabled = true;

        var movement = instance.GetComponent<MonsterNavMeshMovement>();
        if (movement == null)
            movement = instance.AddComponent<MonsterNavMeshMovement>();

        var rotationPoints = ResolveRotationPoints(instance);
        movement.Initialize(
            agent,
            m_MovementCenter,
            m_MovementRange,
            m_Definition.RotationSpeed,
            m_Definition.IsRotated ? m_Definition.Diameter : 0f,
            rotationPoints,
            ResolveRotationCompensationPoints(instance, rotationPoints),
            m_Definition.StuckCheckInterval,
            m_Definition.StuckDuration,
            m_Definition.StuckMinimumMovement,
            m_Definition.RepathCooldown,
            m_Definition.BlockedMovementRatio,
            m_Definition.BlockedArrivalDuration);
        return MonsterMovementType.NavMesh;
    }

    Transform[] ResolveRotationPoints(GameObject instance)
    {
        if (!m_Definition.IsRotated || m_Definition.RotationPointPaths == null)
            return null;

        var points = new Transform[m_Definition.RotationPointPaths.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = instance.transform.Find(m_Definition.RotationPointPaths[i]);

        return points;
    }

    Transform[] ResolveRotationCompensationPoints(GameObject instance, Transform[] rotationPoints)
    {
        if (!m_Definition.IsRotated || rotationPoints == null || rotationPoints.Length == 0)
            return null;

        var points = new List<Transform>();
        foreach (Transform child in instance.transform)
        {
            var containsRotationPoint = false;
            for (var i = 0; i < rotationPoints.Length; i++)
            {
                var rotationPoint = rotationPoints[i];
                if (rotationPoint != null && (rotationPoint == child || rotationPoint.IsChildOf(child)))
                {
                    containsRotationPoint = true;
                    break;
                }
            }

            if (!containsRotationPoint)
                points.Add(child);
        }

        return points.ToArray();
    }

    static void PlaceOnGround(GameObject instance, float groundY)
    {
        var renderer = instance.GetComponentInChildren<Renderer>();
        if (renderer != null)
            instance.transform.position += Vector3.up * (groundY - renderer.bounds.min.y);
    }
}
