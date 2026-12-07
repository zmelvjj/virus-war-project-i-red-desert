using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(UnityEngine.UI.Button))]
public sealed class AugmentCardUI : MonoBehaviour
{
    [SerializeField] UnityEngine.UI.Image artwork;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descriptionText;

    UnityEngine.UI.Button m_Button;

    public void Initialize(AugmentDefinition definition, int offeredLevel, Action<AugmentDefinition> onSelected)
    {
        var sprite = definition.GetCardImage(offeredLevel);
        if (sprite != null && artwork != null)
            artwork.sprite = sprite;

        nameText.text = definition.AugmentName;
        descriptionText.text = definition.GetDescription(offeredLevel);

        m_Button = GetComponent<UnityEngine.UI.Button>();
        m_Button.onClick.AddListener(() => onSelected(definition));
    }

    public void SetInteractable(bool interactable)
    {
        m_Button.interactable = interactable;
    }
}
