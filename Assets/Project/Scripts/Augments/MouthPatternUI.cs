using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MouthPatternUI : MonoBehaviour
{
    [Serializable]
    struct Step
    {
        public GameObject root;
        public UnityEngine.UI.Image background;
        public UnityEngine.UI.Image icon;
        public TMP_Text label;
    }

    [SerializeField] Step[] steps;
    [SerializeField] TMP_Text remainingText;
    [SerializeField] UnityEngine.UI.Image remainingFill;
    [SerializeField] Sprite smallMouthSprite;
    [SerializeField] Sprite mediumMouthSprite;
    [SerializeField] Sprite largeMouthSprite;
    [SerializeField] Color upcomingColor = new(0.18f, 0.20f, 0.25f, 1f);
    [SerializeField] Color currentColor = new(0.82f, 0.58f, 0.10f, 1f);
    [SerializeField] Color completedColor = new(0.12f, 0.52f, 0.25f, 1f);

    static readonly string[] s_Labels = { "Small", "Medium", "Large" };
    int m_Count;

    public void Show(int[] pattern, int count, float timeLimit)
    {
        m_Count = count;
        for (var i = 0; i < steps.Length; i++)
        {
            var step = steps[i];
            if (i < count)
            {
                var mouthSize = pattern[i];
                var sprite = mouthSize == 0 ? smallMouthSprite
                    : mouthSize == 1 ? mediumMouthSprite : largeMouthSprite;
                step.icon.sprite = sprite;
                step.icon.gameObject.SetActive(sprite != null);
                step.label.gameObject.SetActive(sprite == null);
                if (sprite == null)
                    step.label.SetText(s_Labels[mouthSize]);
            }

            step.root.SetActive(i < count);
        }

        SetProgress(0);
        SetRemaining(timeLimit, timeLimit);
        gameObject.SetActive(true);
    }

    public void SetProgress(int currentIndex)
    {
        for (var i = 0; i < m_Count; i++)
        {
            steps[i].background.color = i < currentIndex
                ? completedColor
                : i == currentIndex ? currentColor : upcomingColor;
        }
    }

    public void SetRemaining(float seconds, float total)
    {
        remainingText.SetText("{0:0.0}s / {1:0.0}s", seconds, total);
        remainingFill.fillAmount = Mathf.Clamp01(seconds / total);
    }
}
