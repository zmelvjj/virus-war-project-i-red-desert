using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class GuideMonsterModelSelector : MonoBehaviour
{
    const string k_DragRangeName = "dragRange";

    [SerializeField] Transform modelRoot;
    [SerializeField] MonsterDefinition[] monsterDefinitions;
    [SerializeField, Min(0)] int initialIndex;
    [SerializeField, Min(0f)] float dragRotationSpeed = 0.5f;

    [SerializeField] private TextMeshProUGUI hp_Text, dna_Text, traits_Text;

    GameObject[] m_Models;
    RectTransform m_DragRange;
    Camera m_DragRangeCamera;
    Quaternion m_InitialModelRotation;
    Vector2 m_LastMousePosition;
    bool m_IsDragging;

    void Awake()
    {
        if (modelRoot == null)
        {
            Debug.LogError("[GuideMonsterModelSelector] Model Root가 지정되지 않았습니다.", this);
            enabled = false;
            return;
        }

        m_InitialModelRotation = modelRoot.localRotation;
        CacheDragRange();

        if (monsterDefinitions == null || monsterDefinitions.Length == 0)
        {
            Debug.LogError("[GuideMonsterModelSelector] Monster Definitions가 비어 있습니다.", this);
            enabled = false;
            return;
        }

        m_Models = new GameObject[monsterDefinitions.Length];

        for (var i = 0; i < modelRoot.childCount; i++)
            modelRoot.GetChild(i).gameObject.SetActive(false);

        for (var i = 0; i < monsterDefinitions.Length; i++)
        {
            var definition = monsterDefinitions[i];
            if (definition == null || definition.ModelPrefab == null)
            {
                Debug.LogWarning(
                    $"[GuideMonsterModelSelector] 인덱스 {i}의 MonsterDefinition 또는 Model Prefab이 지정되지 않았습니다.",
                    this);
                continue;
            }

            var model = Instantiate(definition.ModelPrefab, modelRoot, false);
            RemoveNavMeshAgents(model);
            model.name = definition.MonsterName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.Scale(
                model.transform.localScale,
                definition.ScaleCorrection);
            model.SetActive(false);
            m_Models[i] = model;
        }

        ShowModel(initialIndex);
    }

    void Update()
    {
        if (m_DragRange == null || Mouse.current == null)
            return;

        var mouse = Mouse.current;
        var mousePosition = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame
            && RectTransformUtility.RectangleContainsScreenPoint(
                m_DragRange,
                mousePosition,
                m_DragRangeCamera))
        {
            m_IsDragging = true;
            m_LastMousePosition = mousePosition;
        }

        if (!m_IsDragging)
            return;

        if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
        {
            m_IsDragging = false;
            return;
        }

        var deltaX = m_LastMousePosition.x - mousePosition.x;
        modelRoot.Rotate(0f, deltaX * dragRotationSpeed, 0f, Space.Self);
        m_LastMousePosition = mousePosition;
    }

    public void ShowModel(int index)
    {
        if (m_Models == null || index < 0 || index >= m_Models.Length)
            return;

        for (var i = 0; i < m_Models.Length; i++)
        {
            if (m_Models[i] != null)
                m_Models[i].SetActive(i == index);
        }

        var selectedDefinition = monsterDefinitions[index];
        var hp = selectedDefinition.BaseHp;
        var minimumDnaDrop = selectedDefinition.MinimumRewardDNA;
        var maximumDnaDrop = selectedDefinition.MaximumRewardDNA;
        var traits = selectedDefinition.Traits; //MonsterTraitType

        hp_Text.text = $"<color=#6EFBFF>체력</color>\n<color=#FFFFFF>{hp}</color>";
        dna_Text.text = $"<color=#6EFBFF>DNA 획득량</color>\n<color=#FFFFFF>{minimumDnaDrop}~{maximumDnaDrop}개</color>";

        string trait_content = "<color=#6EFBFF>특성 목록</color>";
        if(traits.Count > 0)
        {
            foreach(var item in traits)
            {
                trait_content += $"\n<color=#FFFFFF><size=36>{TraitName(item)}</color></size>";
            }
        }
        else
        {
            trait_content += "\n<color=#FFFFFF><size=36>없음</color></size>";
        }
        
        traits_Text.text = trait_content;

        string TraitName(MonsterTraitType type)
        {
            switch(type)
            {
                case MonsterTraitType.StaminaDrop:
                    return "처치 시 스테미나 드롭";
                case MonsterTraitType.PursedMouthDamage:
                    return "입 각도가 일정 수준 이하일 때 추가 데미지";
                case MonsterTraitType.Split:
                    return "처치 시 2마리로 분열";
                case MonsterTraitType.MouthDeltaDamage:
                    return "직전 공격과 입 각도가 일정 수준 이상 차이나면 추가 데미지";
                case MonsterTraitType.Antibiotic:
                    return "일정 시간 내에 처치하지 못하면 최대 스테미나 감소";
                case MonsterTraitType.HitSpeedBoost:
                    return "피격 시 일정 시간 가속";
                default:
                    return "알 수 없는 특성";
            }
        }
    }

    public void ResetRotation()
    {
        if (modelRoot == null)
            return;

        modelRoot.localRotation = m_InitialModelRotation;
        m_IsDragging = false;
    }

    void CacheDragRange()
    {
        var dragRangeObject = GameObject.Find(k_DragRangeName);
        if (dragRangeObject == null
            || !dragRangeObject.TryGetComponent(out m_DragRange))
        {
            Debug.LogWarning(
                $"[GuideMonsterModelSelector] '{k_DragRangeName}' RectTransform을 찾을 수 없습니다.",
                this);
            return;
        }

        var canvas = m_DragRange.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            m_DragRangeCamera = canvas.worldCamera;
    }

    static void RemoveNavMeshAgents(GameObject model)
    {
        foreach (var agent in model.GetComponentsInChildren<NavMeshAgent>(true))
        {
            agent.enabled = false;
            Destroy(agent);
        }
    }
}
