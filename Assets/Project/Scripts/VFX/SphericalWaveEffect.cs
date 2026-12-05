using UnityEngine;
using System.Collections;

public class SphericalWaveEffect : MonoBehaviour
{
    [Header("Expansion")]
    [SerializeField] private float Duration = 2f;
    [SerializeField] private float MaxRadius = 5f;

    [SerializeField]
    private AnimationCurve ExpansionCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Surface Pulse")]
    [SerializeField] private float CoreRadius = 1f;
    [SerializeField] private float BaseIntensity = 3f;
    [SerializeField] private float SurfacePulseStrength = 8f;
    [SerializeField] private float SurfacePulseWidth = 0.3f;
    [SerializeField] private float Delay = 0.5f;

    [Header("References")]
    [SerializeField] private Transform Wave;
    [SerializeField] private Renderer WaveRenderer;

    private MaterialPropertyBlock PropertyBlock;

    private static readonly int IntensityID =
        Shader.PropertyToID("_Intensity");

    private static readonly int OpacityID =
        Shader.PropertyToID("_Opacity");

    private Coroutine PlayCoroutine;

    private void Awake()
    {
        PropertyBlock = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        Play();
    }

    public void Play()
    {
        if (PlayCoroutine != null)
            StopCoroutine(PlayCoroutine);

        PlayCoroutine = StartCoroutine(PlayEffect());
    }

    private IEnumerator PlayEffect()
    {
        while (true)
        {
            float elapsed = 0f;

            // 파동 확장
            while (elapsed < Duration)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / Duration);

                // 확장 속도 조절
                float easedProgress =
                    ExpansionCurve.Evaluate(progress);

                float radius =
                    Mathf.Lerp(0f, MaxRadius, easedProgress);

                // 구체 확장
                Wave.localScale =
                    Vector3.one * radius * 2f;

                // 표면 통과 시 발광 증가
                float distance =
                    Mathf.Abs(radius - CoreRadius);

                float pulse = Mathf.Exp(
                    -Mathf.Pow(distance / SurfacePulseWidth, 2f)
                );

                float intensity =
                    BaseIntensity +
                    pulse * SurfacePulseStrength;

                // 종료 시 투명도 감소
                float opacity =
                    1f - Mathf.SmoothStep(0.7f, 1f, progress);

                SetShaderValues(intensity, opacity);

                yield return null;
            }

            // 파동 종료
            Wave.localScale = Vector3.zero;
            SetShaderValues(0f, 0f);

            // 다음 파동까지 0.5초 대기
            yield return new WaitForSeconds(Delay);
        }
    }

    private void SetShaderValues(float intensity, float opacity)
    {
        WaveRenderer.GetPropertyBlock(PropertyBlock);

        PropertyBlock.SetFloat(IntensityID, intensity);
        PropertyBlock.SetFloat(OpacityID, opacity);

        WaveRenderer.SetPropertyBlock(PropertyBlock);
    }
}