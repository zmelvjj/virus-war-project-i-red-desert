using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SkillTreeNodeUI : MonoBehaviour, IPointerEnterHandler, 
                                    IPointerExitHandler, IPointerUpHandler, IPointerDownHandler
{
    [SerializeField] string nodeGuid;
    [SerializeField] Image nodeBackgroundImage;
    [SerializeField] Image skillImage;
    [SerializeField, Range(0f, 1f)] float pressedBrightness = 0.72f;
    [SerializeField, Min(0f)] float colorTransitionDuration = 0.12f;

    Color m_NodeColor;
    Color m_SkillColor;
    Material m_NodeMaterial;
    Material m_SkillMaterial;
    Button m_Button;
    Coroutine m_ColorTransition;
    bool m_IsPressed;
    bool m_IsHovered;
    bool m_CanPurchase;

    public static event Action<string> NodePointerDown;
    public static event Action<string> NodePointerUp;
    public static event Action<string> NodePointerEntered;
    public static event Action<string> NodePointerExited;

    public string NodeGuid => nodeGuid;

    public void Initialize(
        string guid,
        Image backgroundImage,
        Image iconImage)
    {
        nodeGuid = guid;
        nodeBackgroundImage = backgroundImage;
        skillImage = iconImage;
    }

    void Awake()
    {
        m_NodeColor = nodeBackgroundImage.color;
        m_SkillColor = skillImage.color;
        m_NodeMaterial = nodeBackgroundImage.material;
        m_SkillMaterial = skillImage.material;
        TryGetComponent(out m_Button);
    }

    void OnDisable()
    {
        m_IsPressed = false;
        StopColorTransition();
        if (m_IsHovered)
            ClearHover();
    }

    internal void ApplyState(SkillNodeState state, bool visible, Material grayscaleMaterial)
    {
        gameObject.SetActive(visible);
        if (!visible)
            return;

        var grayscale = state == SkillNodeState.Locked || state == SkillNodeState.Closed;
        nodeBackgroundImage.material = grayscale ? grayscaleMaterial : m_NodeMaterial;
        skillImage.material = grayscale ? grayscaleMaterial : m_SkillMaterial;
        SetColors(
            m_IsPressed ? Darken(m_NodeColor) : m_NodeColor,
            m_IsPressed ? Darken(m_SkillColor) : m_SkillColor);
    }

    internal void SetPurchasable(bool canPurchase)
    {
        m_CanPurchase = canPurchase;
        if (m_Button != null)
            m_Button.interactable = canPurchase;

        if (canPurchase || !m_IsPressed)
            return;

        m_IsPressed = false;
        StartColorTransition(m_NodeColor, m_SkillColor);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        m_IsHovered = true;
        NodePointerEntered?.Invoke(nodeGuid);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ClearHover();
    }

    void ClearHover()
    {
        m_IsHovered = false;
        NodePointerExited?.Invoke(nodeGuid);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left
            || !m_CanPurchase)
            return;

        m_IsPressed = true;
        NodePointerDown?.Invoke(nodeGuid);
        StartColorTransition(
            Darken(m_NodeColor),
            Darken(m_SkillColor));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !m_IsPressed)
            return;

        m_IsPressed = false;
        var releasedOnNode = RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)transform,
            eventData.position,
            eventData.pressEventCamera);

        StartColorTransition(m_NodeColor, m_SkillColor);
        if (releasedOnNode && m_CanPurchase)
            NodePointerUp?.Invoke(nodeGuid);
    }

    Color Darken(Color color)
    {
        return new Color(
            color.r * pressedBrightness,
            color.g * pressedBrightness,
            color.b * pressedBrightness,
            color.a);
    }

    void StartColorTransition(Color nodeTarget, Color skillTarget)
    {
        StopColorTransition();

        if (colorTransitionDuration <= 0f)
        {
            SetColors(nodeTarget, skillTarget);
            return;
        }

        m_ColorTransition = StartCoroutine(TransitionColors(nodeTarget, skillTarget));
    }

    void StopColorTransition()
    {
        if (m_ColorTransition == null)
            return;

        StopCoroutine(m_ColorTransition);
        m_ColorTransition = null;
    }

    IEnumerator TransitionColors(Color nodeTarget, Color skillTarget)
    {
        var nodeStart = nodeBackgroundImage.color;
        var skillStart = skillImage.color;
        var elapsed = 0f;

        while (elapsed < colorTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(elapsed / colorTransitionDuration);
            t = t * t * (3f - 2f * t);
            SetColors(
                Color.LerpUnclamped(nodeStart, nodeTarget, t),
                Color.LerpUnclamped(skillStart, skillTarget, t));
            yield return null;
        }

        SetColors(nodeTarget, skillTarget);
        m_ColorTransition = null;
    }

    void SetColors(Color nodeColor, Color skillColor)
    {
        nodeBackgroundImage.color = nodeColor;
        skillImage.color = skillColor;
    }
}
