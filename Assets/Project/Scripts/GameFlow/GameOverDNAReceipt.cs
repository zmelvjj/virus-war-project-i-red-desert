using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameOverDNAReceipt : MonoBehaviour
{
    [SerializeField] TMP_Text previousBalanceText;
    [SerializeField] TMP_Text earnedText;
    [SerializeField] TMP_Text totalText;

    internal void SetAmounts(int total, int earned)
    {
        previousBalanceText.text = (total - earned).ToString("N0");
        earnedText.text = $"+{earned:N0}";
        totalText.text = total.ToString("N0");
    }
}
