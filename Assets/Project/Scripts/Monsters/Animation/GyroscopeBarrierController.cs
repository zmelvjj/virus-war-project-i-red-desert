using UnityEngine;

public class GyroscopeBarrierController : MonoBehaviour
{
    [Header("Gyroscope Settings")]
    [SerializeField] private Transform GyroscopeAlignment;
    [SerializeField] private Transform GyroscopeShake;

    [Header("Ring Settings")]
    [SerializeField] private Transform Ring_X;
    [SerializeField] private Transform Ring_Y;
    [SerializeField] private Transform Ring_Z;

    [SerializeField] private float RingXRotationSpeed = 30f;
    [SerializeField] private float RingYRotationSpeed = 40f;
    [SerializeField] private float RingZRotationSpeed = 50f;

    [Header("Alignment")]
    [SerializeField] private float AlignmentSpeed = 5f;

    [Header("Shake")]
    [SerializeField] private float MaxValueDifference = 0.3f;
    [SerializeField] private float ShakeDuration = 0.7f;
    [SerializeField] private float ShakeIntensity = 20f;
    [SerializeField] private float ShakeFrequency = 25f;

    public float PreviousAttackValue = 1f;
    private bool HasPreviousAttackValue = true;

    private Quaternion TargetAlignmentRotation;
    private Quaternion OriginalShakeRotation;

    private float ShakeTimer;
    private float CurrentShakeIntensity;


    private void Awake()
    {
        OriginalShakeRotation = GyroscopeShake.localRotation;
        TargetAlignmentRotation = GyroscopeAlignment.rotation;
    }


    private void Update()
    {
        RotateRings();
        AlignGyroscope();
        UpdateShake();
    }


    // 기본 링 회전
    private void RotateRings()
    {
        Ring_X.Rotate(
            Vector3.right,
            RingXRotationSpeed * Time.deltaTime,
            Space.Self
        );

        Ring_Y.Rotate(
            Vector3.up,
            RingYRotationSpeed * Time.deltaTime,
            Space.Self
        );

        Ring_Z.Rotate(
            Vector3.forward,
            RingZRotationSpeed * Time.deltaTime,
            Space.Self
        );
    }


    // 공격 방향으로 자이로스코프 정렬
    private void AlignGyroscope()
    {
        GyroscopeAlignment.rotation = Quaternion.Slerp(
            GyroscopeAlignment.rotation,
            TargetAlignmentRotation,
            AlignmentSpeed * Time.deltaTime
        );
    }


    // 피격 처리
    public void OnHit()
    {
        float CurrentValue = 0.3f;
        CurrentValue = Mathf.Clamp01(CurrentValue);

        // 월드 원점(0, 0, 0)을 향하는 방향 계산
        Vector3 AttackDirection = -transform.position;
        AttackDirection.y = 0f;

        if (AttackDirection.sqrMagnitude > 0.0001f)
        {
            AttackDirection.Normalize();

            // 현재 공격 방향으로 정렬 목표 갱신
            TargetAlignmentRotation = Quaternion.LookRotation(
                AttackDirection,
                Vector3.up
            );
        }

        // 첫 공격은 비교 대상이 없으므로 진동하지 않음
        if (!HasPreviousAttackValue)
        {
            PreviousAttackValue = CurrentValue;
            HasPreviousAttackValue = true;
            return;
        }

        // 이전 값과 현재 값의 차이
        float Difference = Mathf.Abs(
            CurrentValue - PreviousAttackValue
        );

        PreviousAttackValue = CurrentValue;

        // 수치 차이에 따른 진동 강도 계산
        float Intensity = MaxValueDifference > 0f
            ? Mathf.Clamp01(Difference / MaxValueDifference)
            : (Difference > 0f ? 1f : 0f);

        // 차이가 발생했을 때 진동
        if (Intensity > 0f)
        {
            StartShake(Intensity);
        }
    }


    // 진동 시작
    private void StartShake(float Intensity)
    {
        ShakeTimer = ShakeDuration;
        CurrentShakeIntensity = Intensity;
    }


    // 진동 갱신
    private void UpdateShake()
    {
        if (ShakeTimer > 0f)
        {
            ShakeTimer -= Time.deltaTime;

            float ShakeProgress = ShakeDuration > 0f
                ? Mathf.Clamp01(ShakeTimer / ShakeDuration)
                : 0f;

            float ShakeAmount =
                ShakeProgress *
                ShakeIntensity *
                CurrentShakeIntensity;

            float X = Mathf.Sin(Time.time * ShakeFrequency)
                * ShakeAmount;

            float Y = Mathf.Sin(Time.time * ShakeFrequency * 1.3f)
                * ShakeAmount;

            float Z = Mathf.Sin(Time.time * ShakeFrequency * 0.8f)
                * ShakeAmount;

            GyroscopeShake.localRotation =
                OriginalShakeRotation *
                Quaternion.Euler(X, Y, Z);
        }
        else
        {
            GyroscopeShake.localRotation = Quaternion.Slerp(
                GyroscopeShake.localRotation,
                OriginalShakeRotation,
                10f * Time.deltaTime
            );
        }
    }
}