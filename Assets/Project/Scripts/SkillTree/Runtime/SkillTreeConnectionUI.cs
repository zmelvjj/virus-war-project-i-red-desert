using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SkillTreeConnectionUI : MonoBehaviour
{
    [SerializeField] string parentNodeGuid;
    [SerializeField] string childNodeGuid;

    Image[] m_Segments;
    Material[] m_OriginalMaterials;

    public string ParentNodeGuid => parentNodeGuid;
    public string ChildNodeGuid => childNodeGuid;

    public void Initialize(string parentGuid, string childGuid)
    {
        parentNodeGuid = parentGuid;
        childNodeGuid = childGuid;
    }

    internal void ApplyPresentation(bool visible, Material grayscaleMaterial)
    {
        if (visible)
        {
            if (m_Segments == null)
            {
                m_Segments = GetComponentsInChildren<Image>(true);
                m_OriginalMaterials = new Material[m_Segments.Length];
                for (var i = 0; i < m_Segments.Length; i++)
                    m_OriginalMaterials[i] = m_Segments[i].material;
            }

            for (var i = 0; i < m_Segments.Length; i++)
                m_Segments[i].material = grayscaleMaterial != null ? grayscaleMaterial : m_OriginalMaterials[i];
        }

        gameObject.SetActive(visible);
    }
}
