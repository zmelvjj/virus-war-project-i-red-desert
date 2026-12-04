using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class SkillTreeInfoUI : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] RectTransform panelRect;
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] TextMeshProUGUI stateText;
    [SerializeField] TextMeshProUGUI descriptionText;
    [FormerlySerializedAs("priceText")]
    [SerializeField] TextMeshProUGUI dnaCostText;
    [SerializeField] TextMeshProUGUI statNameText;
    [SerializeField] TextMeshProUGUI valueText;
    [SerializeField] Vector2 pointerOffset = new(18f, -18f);
    [SerializeField] Color lockedColor = new Color32(0x9C, 0xA3, 0xAF, 255);
    [SerializeField] Color closedColor = new Color32(0xE5, 0xA9, 0x3D, 255);
    [SerializeField] Color purchasableColor = new Color32(0x4C, 0xAF, 0x70, 255);
    [SerializeField] Color insufficientDnaColor = new Color32(0xEF, 0x53, 0x50, 255);
    [SerializeField] Color unlockedColor = new Color32(0x62, 0xB5, 0xE5, 255);

    RectTransform m_RectTransform;
    Canvas m_Canvas;
    SkillTreeManager m_Manager;
    string m_CurrentNodeGuid;
    Color m_NormalDnaCostColor;

    public void Initialize(
        GameObject panelObject,
        RectTransform panelTransform,
        TextMeshProUGUI title,
        TextMeshProUGUI state,
        TextMeshProUGUI description,
        TextMeshProUGUI dnaCost,
        TextMeshProUGUI statName,
        TextMeshProUGUI value)
    {
        panel = panelObject;
        panelRect = panelTransform;
        titleText = title;
        stateText = state;
        descriptionText = description;
        dnaCostText = dnaCost;
        statNameText = statName;
        valueText = value;
    }

    void Awake()
    {
        m_RectTransform = (RectTransform)transform;
        m_Canvas = GetComponentInParent<Canvas>();
        m_NormalDnaCostColor = dnaCostText.color;
        panel.SetActive(false);
    }

    void OnEnable()
    {
        SkillTreeNodeUI.NodePointerEntered += HandleNodePointerEntered;
        SkillTreeNodeUI.NodePointerExited += HandleNodePointerExited;
        AttachManager();
    }

    void Start()
    {
        AttachManager();
    }

    void OnDisable()
    {
        SkillTreeNodeUI.NodePointerEntered -= HandleNodePointerEntered;
        SkillTreeNodeUI.NodePointerExited -= HandleNodePointerExited;

        if (m_Manager != null)
            m_Manager.PresentationChanged -= RefreshStatus;

        m_Manager = null;
        Hide();
    }

    void Update()
    {
        if (panel.activeSelf && Mouse.current != null)
            PositionPanel(Mouse.current.position.ReadValue());
    }

    void HandleNodePointerEntered(string nodeGuid)
    {
        AttachManager();
        if (m_Manager == null
            || !m_Manager.IsVisible(nodeGuid)
            || !m_Manager.TryGetNodeData(nodeGuid, out var nodeData))
            return;

        m_CurrentNodeGuid = nodeGuid;
        PopulateInfo(nodeData);
        RefreshStatus();
        panel.SetActive(true);

        if (Mouse.current != null)
            PositionPanel(Mouse.current.position.ReadValue());
    }

    void HandleNodePointerExited(string nodeGuid)
    {
        if (nodeGuid == m_CurrentNodeGuid)
            Hide();
    }

    void Hide()
    {
        m_CurrentNodeGuid = null;
        panel.SetActive(false);
    }

    void AttachManager()
    {
        if (!SkillTreeManager.HasInstance || m_Manager == SkillTreeManager.Instance)
            return;

        if (m_Manager != null)
            m_Manager.PresentationChanged -= RefreshStatus;

        m_Manager = SkillTreeManager.Instance;
        m_Manager.PresentationChanged += RefreshStatus;
    }

    void PopulateInfo(SkillNodeData nodeData)
    {
        var info = nodeData.NodeInfo;
        ApplyFont(info.Font);
        titleText.text = info.MainText;
        descriptionText.text = info.Description;
        dnaCostText.text = $"DNA  {nodeData.DNACost}";
        statNameText.text = info.StatName;
        valueText.text = info.ValueText;
    }

    void RefreshStatus()
    {
        if (m_CurrentNodeGuid == null)
            return;

        if (!m_Manager.IsVisible(m_CurrentNodeGuid))
        {
            Hide();
            return;
        }

        var state = m_Manager.GetState(m_CurrentNodeGuid);
        var insufficientDna = state == SkillNodeState.Open && !m_Manager.CanPurchase(m_CurrentNodeGuid);
        var (label, color) = state switch
        {
            SkillNodeState.Closed => ("해금 조건 미충족", closedColor),
            SkillNodeState.Open when insufficientDna => ("DNA 부족", insufficientDnaColor),
            SkillNodeState.Open => ("구매 가능", purchasableColor),
            SkillNodeState.Unlocked => ("해금 완료", unlockedColor),
            _ => ("잠김", lockedColor)
        };

        stateText.text = label;
        stateText.color = color;
        dnaCostText.color = insufficientDna ? insufficientDnaColor : m_NormalDnaCostColor;
    }

    void ApplyFont(TMP_FontAsset font)
    {
        if (font == null)
            return;

        titleText.font = font;
        stateText.font = font;
        descriptionText.font = font;
        dnaCostText.font = font;
        statNameText.font = font;
        valueText.font = font;
    }

    void PositionPanel(Vector2 screenPosition)
    {
        var camera = m_Canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : m_Canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_RectTransform,
                screenPosition,
                camera,
                out var localPosition))
        {
            return;
        }

        var rootRect = m_RectTransform.rect;
        var panelSize = panelRect.rect.size;
        var targetPosition = localPosition + pointerOffset;
        targetPosition.x = Mathf.Clamp(
            targetPosition.x,
            rootRect.xMin,
            rootRect.xMax - panelSize.x);
        targetPosition.y = Mathf.Clamp(
            targetPosition.y,
            rootRect.yMin + panelSize.y,
            rootRect.yMax);
        panelRect.anchoredPosition = targetPosition;
    }
}
