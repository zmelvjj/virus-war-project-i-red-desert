using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Toggle))]
public sealed class MaskedSwitchToggle : MonoBehaviour
{
    [SerializeField] RectTransform onMask;
    [SerializeField] RectTransform handle;
    [SerializeField, Min(0f)] float animationDuration = 0.18f;

    Toggle m_Toggle;
    RectTransform m_RectTransform;
    float m_Progress;

    void Awake()
    {
        m_Toggle = GetComponent<Toggle>();
        m_RectTransform = (RectTransform)transform;
    }

    void OnEnable()
    {
        m_Progress = m_Toggle.isOn ? 1f : 0f;
        ApplyVisuals();
    }

    void Update()
    {
        var targetProgress = m_Toggle.isOn ? 1f : 0f;
        if (Mathf.Approximately(m_Progress, targetProgress))
            return;

        m_Progress = animationDuration <= 0f
            ? targetProgress
            : Mathf.MoveTowards(
                m_Progress,
                targetProgress,
                Time.unscaledDeltaTime / animationDuration);
        ApplyVisuals();
    }

    void OnRectTransformDimensionsChange()
    {
        if (m_RectTransform != null)
            ApplyVisuals();
    }

    void ApplyVisuals()
    {
        var trackWidth = m_RectTransform.rect.width;
        var handleTravel = Mathf.Max(
            0f,
            (trackWidth - handle.rect.width) * 0.5f);

        var handlePosition = handle.anchoredPosition;
        handlePosition.x = Mathf.Lerp(-handleTravel, handleTravel, m_Progress);
        handle.anchoredPosition = handlePosition;

        onMask.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            trackWidth * m_Progress);
    }
}
