using UnityEngine;
using Unity.Cinemachine;

public class Shake : MonoBehaviour
{
    public static Shake Instance { get; private set; }

    CinemachineBasicMultiChannelPerlin m_Noise;
    GameSettings m_Settings;
    float m_RestingAmplitude;
    float m_ShakeTimer;
    float m_ShakeTimeTotal;
    float m_ShakeIntensity;

    void Awake()
    {
        m_Noise = GetComponent<CinemachineBasicMultiChannelPerlin>();
        m_RestingAmplitude = m_Noise.AmplitudeGain;
    }

    void OnEnable()
    {
        Instance = this;
    }

    void Start()
    {
        m_Settings = GameSettings.Instance;
        if (m_Settings == null)
            return;

        m_Settings.OnCameraShakeEnabledChanged += ApplySetting;
        ApplySetting(m_Settings.CameraShakeEnabled);
    }

    void OnDestroy()
    {
        if (m_Settings != null)
            m_Settings.OnCameraShakeEnabledChanged -= ApplySetting;
    }

    void ApplySetting(bool enableShake)
    {
        m_ShakeTimer = 0f;
        m_Noise.AmplitudeGain = enableShake ? m_RestingAmplitude : 0f;
    }

    void OnDisable()
    {
        if (m_ShakeTimer > 0f)
        {
            m_Noise.AmplitudeGain = m_RestingAmplitude;
            m_ShakeTimer = 0f;
        }

        if (Instance == this)
            Instance = null;
    }

    public void ShakeCamera(float intensity, float time)
    {
        if (GameSettings.HasInstance && !GameSettings.Instance.CameraShakeEnabled)
            return;

        if (m_ShakeTimer <= 0f)
            m_RestingAmplitude = m_Noise.AmplitudeGain;

        m_ShakeTimer = Mathf.Max(m_ShakeTimer, time);
        m_ShakeTimeTotal = m_ShakeTimer;
        m_ShakeIntensity = intensity;
        m_Noise.AmplitudeGain = intensity;
    }

    void Update()
    {
        if (m_ShakeTimer <= 0f)
            return;

        m_ShakeTimer = Mathf.Max(0f, m_ShakeTimer - Time.deltaTime);
        m_Noise.AmplitudeGain = Mathf.Lerp(
            m_RestingAmplitude,
            m_ShakeIntensity,
            m_ShakeTimer / m_ShakeTimeTotal);
    }
}
