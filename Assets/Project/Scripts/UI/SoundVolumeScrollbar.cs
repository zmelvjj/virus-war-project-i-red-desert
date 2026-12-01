using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Scrollbar))]
public sealed class SoundVolumeScrollbar : MonoBehaviour
{
    Scrollbar m_Scrollbar;
    MaskedScrollbarBackground m_Background;
    float m_InitialVolume;

    void Awake()
    {
        m_Scrollbar = GetComponent<Scrollbar>();
        m_Background = GetComponent<MaskedScrollbarBackground>();
    }

    void OnEnable()
    {
        m_InitialVolume = GameSettings.Instance.SoundVolume;
        SyncVolume(m_InitialVolume);
        m_Scrollbar.onValueChanged.AddListener(SetVolume);
        GameSettings.Instance.OnSoundVolumeChanged += SyncVolume;
    }

    void OnDisable()
    {
        m_Scrollbar.onValueChanged.RemoveListener(SetVolume);
        if (!GameSettings.HasInstance)
            return;

        var settings = GameSettings.Instance;
        settings.OnSoundVolumeChanged -= SyncVolume;
        if (settings.SoundVolume != m_InitialVolume && SaveManager.HasInstance)
        {
            SaveManager.Instance.Save();
        }
    }

    void SyncVolume(float volume)
    {
        m_Scrollbar.SetValueWithoutNotify(volume);
        if (m_Background != null)
            m_Background.UpdateMask();
    }

    void SetVolume(float volume)
    {
        GameSettings.Instance.SetSoundVolume(volume);
    }
}
