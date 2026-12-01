using UnityEngine;

[DisallowMultipleComponent]
public sealed class SettingsUIController : MonoBehaviour
{
    [SerializeField] UnityEngine.UI.Toggle cameraToggle;
    [SerializeField] UnityEngine.UI.Toggle damageDisplayToggle;
    [SerializeField] UnityEngine.UI.Toggle cameraShakeToggle;

    void OnEnable()
    {
        if (cameraShakeToggle != null)
            cameraShakeToggle.onValueChanged.AddListener(SetCameraShake);
        AttachSettings();
        SyncFromSettings();
    }

    void Start()
    {
        AttachSettings();
        SyncFromSettings();
    }

    void OnDisable()
    {
        if (cameraShakeToggle != null)
            cameraShakeToggle.onValueChanged.RemoveListener(SetCameraShake);
        if (!GameSettings.HasInstance)
            return;

        GameSettings.Instance.OnCameraVisibleChanged -= HandleCameraChanged;
        GameSettings.Instance.OnDamageDisplayVisibleChanged -= HandleDamageChanged;
        GameSettings.Instance.OnCameraShakeEnabledChanged -= HandleCameraShakeChanged;
    }

    void AttachSettings()
    {
        if (!GameSettings.HasInstance)
            return;

        GameSettings.Instance.OnCameraVisibleChanged -= HandleCameraChanged;
        GameSettings.Instance.OnDamageDisplayVisibleChanged -= HandleDamageChanged;
        GameSettings.Instance.OnCameraShakeEnabledChanged -= HandleCameraShakeChanged;
        GameSettings.Instance.OnCameraVisibleChanged += HandleCameraChanged;
        GameSettings.Instance.OnDamageDisplayVisibleChanged += HandleDamageChanged;
        GameSettings.Instance.OnCameraShakeEnabledChanged += HandleCameraShakeChanged;
    }

    void SyncFromSettings()
    {
        if (!GameSettings.HasInstance)
            return;

        cameraToggle.SetIsOnWithoutNotify(GameSettings.Instance.CameraVisible);
        damageDisplayToggle.SetIsOnWithoutNotify(
            GameSettings.Instance.DamageDisplayVisible);
        HandleCameraShakeChanged(GameSettings.Instance.CameraShakeEnabled);
    }

    void HandleCameraChanged(bool visible)
    {
        cameraToggle.SetIsOnWithoutNotify(visible);
    }

    void HandleDamageChanged(bool visible)
    {
        damageDisplayToggle.SetIsOnWithoutNotify(visible);
    }

    void SetCameraShake(bool enabled)
    {
        GameSettings.Instance.SetCameraShakeEnabled(enabled);
    }

    void HandleCameraShakeChanged(bool enabled)
    {
        if (cameraShakeToggle != null)
            cameraShakeToggle.SetIsOnWithoutNotify(enabled);
    }
}
