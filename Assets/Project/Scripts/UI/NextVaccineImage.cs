using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NextVaccineImage : MonoBehaviour
{
    [SerializeField] List<Sprite> vaccineImages;
    [SerializeField] Image targetImage;

    StageManager m_StageManager;

    void OnEnable()
    {
        AttachStageManager();
    }

    void Start()
    {
        AttachStageManager();
        RefreshImage();
    }

    void OnDisable()
    {
        if (m_StageManager != null)
            m_StageManager.OnStageChanged -= HandleStageChanged;

        m_StageManager = null;
    }

    void AttachStageManager()
    {
        if (!StageManager.HasInstance || m_StageManager == StageManager.Instance)
            return;

        if (m_StageManager != null)
            m_StageManager.OnStageChanged -= HandleStageChanged;

        m_StageManager = StageManager.Instance;
        m_StageManager.OnStageChanged += HandleStageChanged;
    }

    void HandleStageChanged(StageData stage)
    {
        RefreshImage();
    }

    void RefreshImage()
    {
        if (m_StageManager == null)
            return;

        int nextStageIndex = m_StageManager.CurrentStageIndex + 1;
        targetImage.sprite = nextStageIndex >= 0 && nextStageIndex < vaccineImages.Count
            ? vaccineImages[nextStageIndex]
            : null;
    }
}
