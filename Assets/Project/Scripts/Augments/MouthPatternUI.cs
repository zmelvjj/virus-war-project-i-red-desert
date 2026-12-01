using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MouthPatternUI : MonoBehaviour
{
    [SerializeField] RectTransform stepRow;
    [SerializeField] UnityEngine.UI.Image stepPrefab;
    [SerializeField] TMP_Text remainingText;
    [SerializeField] UnityEngine.UI.Image remainingFill;
    [SerializeField] Color upcomingColor = new(0.18f, 0.20f, 0.25f, 1f);
    [SerializeField] Color currentColor = new(0.82f, 0.58f, 0.10f, 1f);
    [SerializeField] Color completedColor = new(0.12f, 0.52f, 0.25f, 1f);

    static readonly string[] s_Labels = { "Small", "Medium", "Large" };
    readonly List<(UnityEngine.UI.Image Background, TMP_Text Label)> m_Steps = new();
    int m_Count;

    public void Show(int[] pattern, int count, float timeLimit)
    {
        m_Count = count;
        while (m_Steps.Count < count)
        {
            var element = Instantiate(stepPrefab, stepRow);
            m_Steps.Add((element, element.GetComponentInChildren<TMP_Text>(true)));
        }

        for (var i = 0; i < m_Steps.Count; i++)
        {
            var step = m_Steps[i];
            step.Background.gameObject.SetActive(i < count);
            if (i < count)
                step.Label.text = s_Labels[pattern[i]];
        }

        SetProgress(0);
        SetRemaining(timeLimit, timeLimit);
        gameObject.SetActive(true);
    }

    public void SetProgress(int currentIndex)
    {
        for (var i = 0; i < m_Count; i++)
        {
            m_Steps[i].Background.color = i < currentIndex
                ? completedColor
                : i == currentIndex ? currentColor : upcomingColor;
        }
    }

    public void SetRemaining(float seconds, float total)
    {
        remainingText.SetText("{0:0.0}s", seconds);
        remainingFill.fillAmount = seconds / total;
    }
}
