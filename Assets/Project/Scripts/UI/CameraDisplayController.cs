using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.RawImage))]
public sealed class CameraDisplayController : MonoBehaviour
{
    GameSettings m_Settings;
    bool m_HiddenByUpgrade;

    void Start()
    {
        SetHiddenByUpgrade(m_HiddenByUpgrade);
    }

    void OnDestroy()
    {
        if (m_Settings != null)
            m_Settings.OnCameraVisibleChanged -= ApplyVisibility;
    }

    public void SetHiddenByUpgrade(bool hidden)
    {
        m_HiddenByUpgrade = hidden;
        if (m_Settings == null && GameSettings.HasInstance)
        {
            m_Settings = GameSettings.Instance;
            m_Settings.OnCameraVisibleChanged += ApplyVisibility;
        }

        ApplyVisibility(m_Settings == null || m_Settings.CameraVisible);
    }

    void ApplyVisibility(bool visible)
    {
        gameObject.SetActive(visible && !m_HiddenByUpgrade);
    }
}
