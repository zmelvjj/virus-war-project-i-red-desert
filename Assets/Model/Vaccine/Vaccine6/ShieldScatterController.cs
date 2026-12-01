using System.Collections;
using UnityEngine;

public class ShieldScatterController : MonoBehaviour
{
    [Header("Shield Panels")]
    [SerializeField] private Transform[] ShieldPanels;

    [Header("Scatter Settings")]
    [SerializeField] private float ScatterDuration = 2f;
    [SerializeField] private float ScatterDistance = 1f;
    [SerializeField] private int ScatterPanelCount = 2;

    [Header("Scatter Direction")]
    [SerializeField] private float RandomSpread = 0.3f;

    private Vector3[] OriginalLocalPositions;
    private bool[] IsScattering;

    private void Awake()
    {
        OriginalLocalPositions = new Vector3[ShieldPanels.Length];
        IsScattering = new bool[ShieldPanels.Length];

        for (int i = 0; i < ShieldPanels.Length; i++)
        {
            OriginalLocalPositions[i] = ShieldPanels[i].localPosition;
        }
    }

    /// <summary>
    /// 공격 원점 (0, 0, 0)에서 공격받았을 때 호출
    /// </summary>
    public void HitFromOrigin()
    {
        // 몬스터의 XZ 위치를 이용하여 공격 방향 계산
        Vector3 MonsterDirection = new Vector3(
            transform.position.x,
            0f,
            transform.position.z
        ).normalized;

        // 몬스터에서 공격 원점으로 향하는 방향
        Vector3 HitDirection = -MonsterDirection;

        int[] TargetPanels = FindClosestPanels(HitDirection);

        foreach (int Index in TargetPanels)
        {
            if (Index < 0 || IsScattering[Index])
                continue;

            StartCoroutine(ScatterPanel(Index, HitDirection));
        }
    }

    /// <summary>
    /// 공격 방향에 가까운 패널들을 찾는다.
    /// </summary>
    private int[] FindClosestPanels(Vector3 HitDirection)
    {
        int Count = Mathf.Min(ScatterPanelCount, ShieldPanels.Length);

        int[] Result = new int[Count];
        float[] Angles = new float[ShieldPanels.Length];

        // 각 패널의 방향 계산
        for (int i = 0; i < ShieldPanels.Length; i++)
        {
            Vector3 PanelWorldDirection = ShieldPanels[i].parent.position;

            PanelWorldDirection -= transform.position;

            PanelWorldDirection.y = 0f;

            PanelWorldDirection.Normalize();

            Angles[i] = Vector3.Angle(
                PanelWorldDirection,
                HitDirection
            );
        }

        // 각도 순으로 가장 가까운 패널 선정
        for (int i = 0; i < Count; i++)
        {
            int ClosestIndex = -1;
            float ClosestAngle = float.MaxValue;

            for (int j = 0; j < ShieldPanels.Length; j++)
            {
                bool AlreadySelected = false;

                for (int k = 0; k < i; k++)
                {
                    if (Result[k] == j)
                    {
                        AlreadySelected = true;
                        break;
                    }
                }

                if (AlreadySelected)
                    continue;

                if (Angles[j] < ClosestAngle)
                {
                    ClosestAngle = Angles[j];
                    ClosestIndex = j;
                }
            }

            Result[i] = ClosestIndex;
        }

        return Result;
    }

    /// <summary>
    /// 개별 방패를 흩어뜨렸다가 복귀시킨다.
    /// </summary>
    private IEnumerator ScatterPanel(int Index, Vector3 HitDirection)
    {
        IsScattering[Index] = true;

        Transform Panel = ShieldPanels[Index];

        Vector3 OriginalPosition = OriginalLocalPositions[Index];

        // 흩어지는 방향 계산
        Vector3 ScatterDirection = HitDirection;

        ScatterDirection += Random.insideUnitSphere * RandomSpread;

        ScatterDirection.y = 0f;

        ScatterDirection.Normalize();

        Vector3 TargetPosition =
            OriginalPosition + ScatterDirection * ScatterDistance;

        float HalfDuration = ScatterDuration * 0.5f;

        // -------------------------
        // 흩어짐
        // -------------------------

        float ElapsedTime = 0f;

        while (ElapsedTime < HalfDuration)
        {
            ElapsedTime += Time.deltaTime;

            float T = Mathf.Clamp01(ElapsedTime / HalfDuration);

            // 부드러운 이동
            T = Mathf.SmoothStep(0f, 1f, T);

            Panel.localPosition = Vector3.Lerp(
                OriginalPosition,
                TargetPosition,
                T
            );

            yield return null;
        }

        Panel.localPosition = TargetPosition;

        // -------------------------
        // 복귀
        // -------------------------

        ElapsedTime = 0f;

        while (ElapsedTime < HalfDuration)
        {
            ElapsedTime += Time.deltaTime;

            float T = Mathf.Clamp01(ElapsedTime / HalfDuration);

            T = Mathf.SmoothStep(0f, 1f, T);

            Panel.localPosition = Vector3.Lerp(
                TargetPosition,
                OriginalPosition,
                T
            );

            yield return null;
        }

        Panel.localPosition = OriginalPosition;

        IsScattering[Index] = false;
    }
}