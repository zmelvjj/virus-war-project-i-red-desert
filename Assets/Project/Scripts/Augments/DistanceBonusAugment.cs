using UnityEngine;

[DisallowMultipleComponent]
public sealed class DistanceBonusAugment : MonoBehaviour
{
    [SerializeField] PlayerRangeController player;
    [SerializeField] RangeDamageDealer rangeVisual;
    [SerializeField] Texture2D nearBandTexture;
    [SerializeField] Texture2D middleBandTexture;
    [SerializeField] Texture2D farBandTexture;
    [SerializeField, Min(0.1f)] float switchInterval = 4.5f;
    [SerializeField] Vector2 nearBand = new(0.15f, 0.40f);
    [SerializeField] Vector2 middleBand = new(0.40f, 0.65f);
    [SerializeField] Vector2 farBand = new(0.65f, 0.90f);
    [SerializeField] Vector2 level1BonusAndWidth = new(0.50f, 1f);
    [SerializeField] Vector2 level2BonusAndWidth = new(0.75f, 1.5f);
    [SerializeField] Vector2 level3BonusAndWidth = new(1f, 2f);

    float m_NextSwitch;
    GameFlowManager m_Flow;

    public static DistanceBonusAugment Instance { get; private set; }
    public int ActiveBand { get; private set; } = -1;
    public float RemainingSwitchTime => ActiveBand < 0 ? 0f : Mathf.Max(0f, m_NextSwitch - GameFlowManager.CombatTime);
    public Vector2 ActiveRadii => ActiveBand < 0 ? Vector2.zero : CalculateRadii();
    public float MinimumRadius => ActiveRadii.x;
    public float MaximumRadius => ActiveRadii.y;

    int Level => AugmentManager.Instance?.GetLevel(AugmentType.DistanceBonus) ?? 0;
    Vector2 Settings => Level == 3 ? level3BonusAndWidth : Level == 2 ? level2BonusAndWidth : level1BonusAndWidth;

    void OnEnable() => Instance = this;

    void Start()
    {
        m_Flow = GameFlowManager.Instance;
        m_Flow.OnGameFlowStateChanged += HandleStateChanged;
        m_Flow.OnRunRestarted += ResetRun;
    }

    void OnDestroy()
    {
        if (m_Flow != null)
        {
            m_Flow.OnGameFlowStateChanged -= HandleStateChanged;
            m_Flow.OnRunRestarted -= ResetRun;
        }
    }

    void OnDisable()
    {
        ResetRun();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!GameFlowManager.IsCombatActive || Level == 0)
        {
            if (ActiveBand >= 0 && !GameFlowManager.IsPaused)
                ResetRun();
            return;
        }

        if (GameFlowManager.CombatTime < m_NextSwitch)
            return;

        ActiveBand = ActiveBand < 0
            ? Random.Range(0, 3)
            : (ActiveBand + Random.Range(1, 3)) % 3;
        m_NextSwitch = GameFlowManager.CombatTime + switchInterval;
        if (rangeVisual != null)
        {
            var texture = ActiveBand == 0 ? nearBandTexture : ActiveBand == 1 ? middleBandTexture : farBandTexture;
            rangeVisual.SetDistanceBandTexture(texture);
        }
    }

    public int ApplyReward(int reward, Vector3 deathPosition)
    {
        if (!GameFlowManager.IsCombatActive || ActiveBand < 0 || Level == 0)
            return reward;

        var offset = deathPosition - player.transform.position;
        offset.y = 0f;
        var radii = CalculateRadii();
        if (offset.sqrMagnitude < radii.x * radii.x || offset.sqrMagnitude > radii.y * radii.y)
            return reward;

        return Mathf.RoundToInt(reward * (1f + Settings.x));
    }

    Vector2 CalculateRadii()
    {
        var radius = player.AttackRadius;
        var band = ActiveBand == 0 ? nearBand : ActiveBand == 1 ? middleBand : farBand;
        var center = (band.x + band.y) * 0.5f;
        var halfWidth = (band.y - band.x) * 0.5f * Settings.y;
        return radius * new Vector2(Mathf.Clamp01(center - halfWidth), Mathf.Clamp01(center + halfWidth));
    }

    void HandleStateChanged(GameFlowState state)
    {
        if (state != GameFlowState.MainGame)
            ResetRun();
    }

    void ResetRun()
    {
        if (ActiveBand >= 0 && rangeVisual != null)
            rangeVisual.SetDistanceBandTexture(null);
        ActiveBand = -1;
        m_NextSwitch = 0f;
    }
}
