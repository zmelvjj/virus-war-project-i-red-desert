using UnityEngine;

[DisallowMultipleComponent]
public sealed class SettingsUIController : MonoBehaviour
{
    [SerializeField] UnityEngine.UI.Toggle cameraToggle;
    [SerializeField] UnityEngine.UI.Toggle damageDisplayToggle;
    [SerializeField] UnityEngine.UI.Toggle cameraShakeToggle;

    GameSettings m_Settings;

    void OnEnable()
    {
        cameraToggle.onValueChanged.AddListener(SetCameraVisible);
        damageDisplayToggle.onValueChanged.AddListener(SetDamageDisplayVisible);
        if (cameraShakeToggle != null)
            cameraShakeToggle.onValueChanged.AddListener(SetCameraShake);
        AttachSettings();
    }

    void Start()
    {
        AttachSettings();
    }

    void OnDisable()
    {
        cameraToggle.onValueChanged.RemoveListener(SetCameraVisible);
        damageDisplayToggle.onValueChanged.RemoveListener(SetDamageDisplayVisible);
        if (cameraShakeToggle != null)
            cameraShakeToggle.onValueChanged.RemoveListener(SetCameraShake);
        if (m_Settings == null)
            return;

        m_Settings.OnCameraVisibleChanged -= HandleCameraChanged;
        m_Settings.OnDamageDisplayVisibleChanged -= HandleDamageChanged;
        m_Settings.OnCameraShakeEnabledChanged -= HandleCameraShakeChanged;
        m_Settings = null;
    }

    void AttachSettings()
    {
        if (m_Settings != null || !GameSettings.HasInstance)
            return;

        m_Settings = GameSettings.Instance;
        m_Settings.OnCameraVisibleChanged += HandleCameraChanged;
        m_Settings.OnDamageDisplayVisibleChanged += HandleDamageChanged;
        m_Settings.OnCameraShakeEnabledChanged += HandleCameraShakeChanged;
        HandleCameraChanged(m_Settings.CameraVisible);
        HandleDamageChanged(m_Settings.DamageDisplayVisible);
        HandleCameraShakeChanged(m_Settings.CameraShakeEnabled);
    }

    void HandleCameraChanged(bool visible)
    {
        cameraToggle.SetIsOnWithoutNotify(visible);
    }

    void HandleDamageChanged(bool visible)
    {
        damageDisplayToggle.SetIsOnWithoutNotify(visible);
    }

    void SetCameraVisible(bool visible) => m_Settings.SetCameraVisible(visible);
    void SetDamageDisplayVisible(bool visible) => m_Settings.SetDamageDisplayVisible(visible);
    void SetCameraShake(bool enabled) => m_Settings.SetCameraShakeEnabled(enabled);

    void HandleCameraShakeChanged(bool enabled)
    {
        if (cameraShakeToggle != null)
            cameraShakeToggle.SetIsOnWithoutNotify(enabled);
    }
}
