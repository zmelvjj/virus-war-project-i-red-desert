using UnityEngine;

public class ShieldController : MonoBehaviour
{
    [Header("Shield Settings")]
    [SerializeField] private Transform[] ShieldAxes = new Transform[6];
    [SerializeField] private Transform ShieldRotationAxes;

    [Header("Rotation")]
    [SerializeField] private float RotationSpeed = 30f;
    [SerializeField] private Vector3 InitialRotationAxis = Vector3.forward;

    [SerializeField] private Vector2 AxisChangeInterval = new Vector2(2f, 4f);
    [SerializeField] private float AxisChangeAngle = 30f;
    [SerializeField] private float AxisChangeSmoothness = 2f;

    [Header("Shield Scale")]
    [SerializeField] private float MaxShieldScale = 1.15f;

    private Vector3 CurrentRotationAxis;
    private Vector3 TargetRotationAxis;

    private float AxisChangeTimer;
    private float NextAxisChangeTime;

    private Vector3[] OriginalScales;

    private void Awake()
    {
        OriginalScales = new Vector3[ShieldAxes.Length];

        for (int i = 0; i < ShieldAxes.Length; i++)
        {
            OriginalScales[i] = ShieldAxes[i].GetChild(0).localScale;
        }

        CurrentRotationAxis = InitialRotationAxis.normalized;
        TargetRotationAxis = CurrentRotationAxis;

        NextAxisChangeTime = Random.Range(
            AxisChangeInterval.x,
            AxisChangeInterval.y
        );

        //MouthOpenTracker.instance.mouthOpenChanged += SetShieldScale();
    }

    private void Update()
    {
        RotateShields();
    }

    // ---------------------------------
    // 기본 회전
    // ---------------------------------

    private void RotateShields()
    {
        AxisChangeTimer += Time.deltaTime;

        if (AxisChangeTimer >= NextAxisChangeTime)
        {
            AxisChangeTimer = 0f;

            Vector3 RandomDirection = Random.insideUnitSphere.normalized;

            TargetRotationAxis = Vector3.RotateTowards(
                CurrentRotationAxis,
                RandomDirection,
                AxisChangeAngle * Mathf.Deg2Rad,
                0f
            ).normalized;

            NextAxisChangeTime = Random.Range(
                AxisChangeInterval.x,
                AxisChangeInterval.y
            );
        }

        CurrentRotationAxis = Vector3.Slerp(
            CurrentRotationAxis,
            TargetRotationAxis,
            AxisChangeSmoothness * Time.deltaTime
        ).normalized;

        ShieldRotationAxes.Rotate(
            CurrentRotationAxis,
            RotationSpeed * Time.deltaTime,
            Space.Self
        );
    }

    // ---------------------------------
    // 실드 크기 조절
    // ---------------------------------

    public void SetShieldScale(float Value)
    {
        Value = Mathf.Clamp01(Value);

        float ScaleMultiplier;

        if (Value <= 0.3f)
        {
            ScaleMultiplier = 0f;
        }
        else
        {
            float T = Mathf.InverseLerp(0.3f, 1f, Value);

            ScaleMultiplier = Mathf.Lerp(
                0f,
                MaxShieldScale,
                T
            );
        }

        for (int i = 0; i < ShieldAxes.Length; i++)
        {
            Transform ShieldModel = ShieldAxes[i].GetChild(0);

            ShieldModel.localScale =
                OriginalScales[i] * ScaleMultiplier;
        }
    }
}