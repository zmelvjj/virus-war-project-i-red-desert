using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Renderer))]
public class RangeDamageDealer : MonoBehaviour
{
    static readonly int s_BaseMap = Shader.PropertyToID("_BaseMap");

    [SerializeField] Material hitMaterial;
    [SerializeField, Min(0.01f)] float projectileSpeed = 10f;
    [SerializeField] Color normalRangeColor = Color.red;
    [SerializeField] Color comboRangeColor = Color.yellow;
    [SerializeField] SneezeParticleController sneezeParticleController;

    BoxCollider m_RangeCollider;
    Renderer m_RangeRenderer;
    MaterialPropertyBlock m_RangePropertyBlock;
    Texture m_OriginalRangeTexture;
    Texture m_DistanceBandTexture;
    readonly List<AttackPulse> m_Pulses = new();
    readonly Collider[] m_OverlapResults = new Collider[32];
    readonly HashSet<MonsterEntity> m_PotentialTargets = new();
    float m_AttackElapsed;
    bool m_IsComboColor;
    bool m_HasPreviousMouthOpen;
    float m_PreviousMouthOpen;

    void Awake()
    {
        m_RangeCollider = GetComponent<BoxCollider>();
        m_RangeRenderer = GetComponent<Renderer>();
        m_RangePropertyBlock = new MaterialPropertyBlock();
        m_OriginalRangeTexture = m_RangeRenderer.sharedMaterial.GetTexture(s_BaseMap);
        SetRangeColor(false, true);
    }

    void Update()
    {
        if (GameFlowManager.IsPaused)
            return;

        if (!GameFlowManager.IsMainGameState)
        {
            m_AttackElapsed = 0f;
            m_Pulses.Clear();
            m_HasPreviousMouthOpen = false;
            SetRangeColor(false);
            return;
        }

        m_AttackElapsed += Time.deltaTime;
        var attackInterval = 1f / PlayerStats.Instance.AttackSpeed;
        while (m_AttackElapsed >= attackInterval)
        {
            m_AttackElapsed -= attackInterval;
            FirePulse();
            sneezeParticleController.Fire();
        }

        AdvancePulses(Time.deltaTime);
    }

    void FirePulse()
    {
        var colliderCenter = m_RangeCollider.center;
        var halfSize = m_RangeCollider.size * 0.5f;
        var start = transform.TransformPoint(new Vector3(
            colliderCenter.x,
            colliderCenter.y,
            colliderCenter.z - halfSize.z));
        var end = transform.TransformPoint(new Vector3(
            colliderCenter.x,
            colliderCenter.y,
            colliderCenter.z + halfSize.z));
        var direction = end - start;
        var distance = direction.magnitude;
        var normalizedDirection = direction / distance;
        var width = transform.TransformVector(
            Vector3.right * m_RangeCollider.size.x).magnitude;
        var height = transform.TransformVector(
            Vector3.up * m_RangeCollider.size.y).magnitude;
        var baseDamage = AbilityManager.Instance.ResolveBasicAttackBaseDamage(
            PlayerStats.Instance.Damage,
            out var comboTriggered);
        if (SkillEffectSystem.HasInstance)
        {
            baseDamage = SkillEffectSystem.Instance.ApplyMultiTargetDamage(
                baseDamage,
                HasMultipleTargets(
                    start,
                    normalizedDirection,
                    transform.rotation,
                    width,
                    height,
                    distance));
        }
        SetRangeColor(comboTriggered);
        SampleMouthOpen(out var mouthOpenDecrease, out var mouthOpenDifference);

        m_Pulses.Add(new AttackPulse(
            start,
            normalizedDirection,
            transform.rotation,
            width,
            height,
            distance,
            projectileSpeed,
            baseDamage,
            comboTriggered,
            mouthOpenDecrease,
            mouthOpenDifference));
        GameSoundPlayer.Request(GameSound.Attack);
    }

    void SampleMouthOpen(
        out float mouthOpenDecrease,
        out float mouthOpenDifference)
    {
        mouthOpenDecrease = 0f;
        mouthOpenDifference = 0f;
        if (!MouthOpenTracker.HasInstance || !MouthOpenTracker.Instance.HasFace)
        {
            m_HasPreviousMouthOpen = false;
            return;
        }

        var currentMouthOpen = MouthOpenTracker.Instance.MouthOpen;
        if (m_HasPreviousMouthOpen)
        {
            var delta = currentMouthOpen - m_PreviousMouthOpen;
            mouthOpenDecrease = Mathf.Max(0f, -delta);
            mouthOpenDifference = Mathf.Abs(delta);
        }

        m_PreviousMouthOpen = currentMouthOpen;
        m_HasPreviousMouthOpen = true;
    }

    bool HasMultipleTargets(
        Vector3 start,
        Vector3 direction,
        Quaternion rotation,
        float width,
        float height,
        float distance)
    {
        m_PotentialTargets.Clear();
        var hitCount = Physics.OverlapBoxNonAlloc(
            start + direction * (distance * 0.5f),
            new Vector3(width * 0.5f, height * 0.5f, distance * 0.5f),
            m_OverlapResults,
            rotation);

        for (var i = 0; i < hitCount; i++)
        {
            var monster = m_OverlapResults[i].GetComponentInParent<MonsterEntity>();
            if (monster != null
                && monster.CurrentHp > 0
                && m_PotentialTargets.Add(monster)
                && m_PotentialTargets.Count >= 2)
            {
                return true;
            }
        }

        return false;
    }

    void AdvancePulses(float deltaTime)
    {
        for (var i = m_Pulses.Count - 1; i >= 0; i--)
        {
            var pulse = m_Pulses[i];
            var previousDistance = pulse.TravelledDistance;
            pulse.TravelledDistance = Mathf.Min(
                pulse.Distance,
                pulse.TravelledDistance + pulse.Speed * deltaTime);
            HitPulseOverlap(pulse, previousDistance);

            if (pulse.TravelledDistance >= pulse.Distance)
                m_Pulses.RemoveAt(i);
        }
    }

    void HitPulseOverlap(AttackPulse pulse, float previousDistance)
    {
        var sweepDistance = pulse.TravelledDistance - previousDistance;
        var center = pulse.Start
            + pulse.Direction * (previousDistance + sweepDistance * 0.5f);
        var hitCount = Physics.OverlapBoxNonAlloc(
            center,
            new Vector3(
                pulse.Width * 0.5f,
                pulse.Height * 0.5f,
                sweepDistance * 0.5f),
            m_OverlapResults,
            pulse.Rotation);

        for (var i = 0; i < hitCount; i++)
        {
            var monster = m_OverlapResults[i].GetComponentInParent<MonsterEntity>();
            if (monster == null
                || monster.CurrentHp <= 0
                || !pulse.HitTargets.Add(monster))
            {
                continue;
            }

            var hitPosition = monster.transform.position;
            var damageResult = AbilityManager.Instance.ResolveBasicAttackDamage(
                pulse.BaseDamage,
                monster);
            var finalDamage = monster.ApplyBasicAttackTraitDamage(
                pulse.BaseDamage,
                pulse.MouthOpenDecrease,
                pulse.MouthOpenDifference,
                damageResult.FinalDamage);
            finalDamage = monster.TakeDamage(finalDamage, hitMaterial);
            if (damageResult.IsCritical)
                AbilityManager.Instance.Critical.ApplyMark(monster);

            damageResult = new DamageResult(
                monster,
                finalDamage,
                damageResult.IsCritical,
                pulse.ComboTriggered ? DamagePopupStyle.Combo : damageResult.PopupStyle);
            DamagePopupManager.Instance.ShowDamage(damageResult);
            BasicAttackEvents.Raise(new BasicAttackHit(
                monster,
                hitPosition,
                pulse.Start,
                damageResult.FinalDamage));
        }
    }

    public void SetDistanceBandTexture(Texture texture)
    {
        if (m_DistanceBandTexture == texture)
            return;

        m_DistanceBandTexture = texture;
        SetRangeColor(m_IsComboColor, true);
    }

    void SetRangeColor(bool comboTriggered, bool force = false)
    {
        if (!force && m_IsComboColor == comboTriggered)
            return;

        m_IsComboColor = comboTriggered;
        var color = comboTriggered ? comboRangeColor : normalRangeColor;
        if (!comboTriggered && m_DistanceBandTexture != null)
            color = new Color(1f, 1f, 1f, color.a);

        m_RangeRenderer.GetPropertyBlock(m_RangePropertyBlock);
        var texture = m_DistanceBandTexture != null ? m_DistanceBandTexture : m_OriginalRangeTexture;
        m_RangePropertyBlock.SetTexture(s_BaseMap, texture != null ? texture : Texture2D.whiteTexture);
        m_RangePropertyBlock.SetColor("_BaseColor", color);
        m_RangePropertyBlock.SetColor("_Color", color);
        m_RangeRenderer.SetPropertyBlock(m_RangePropertyBlock);
    }

    sealed class AttackPulse
    {
        public readonly Vector3 Start;
        public readonly Vector3 Direction;
        public readonly Quaternion Rotation;
        public readonly float Width;
        public readonly float Height;
        public readonly float Distance;
        public readonly float Speed;
        public readonly float BaseDamage;
        public readonly bool ComboTriggered;
        public readonly float MouthOpenDecrease;
        public readonly float MouthOpenDifference;
        public readonly HashSet<MonsterEntity> HitTargets = new();

        public float TravelledDistance;

        public AttackPulse(
            Vector3 start,
            Vector3 direction,
            Quaternion rotation,
            float width,
            float height,
            float distance,
            float speed,
            float baseDamage,
            bool comboTriggered,
            float mouthOpenDecrease,
            float mouthOpenDifference)
        {
            Start = start;
            Direction = direction;
            Rotation = rotation;
            Width = width;
            Height = height;
            Distance = distance;
            Speed = speed;
            BaseDamage = baseDamage;
            ComboTriggered = comboTriggered;
            MouthOpenDecrease = mouthOpenDecrease;
            MouthOpenDifference = mouthOpenDifference;
        }
    }
}
