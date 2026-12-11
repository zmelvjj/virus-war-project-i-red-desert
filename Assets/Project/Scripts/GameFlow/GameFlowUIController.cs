using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameFlowUIController : MonoBehaviour
{
    [SerializeField] GameStaminaController staminaController;
    [SerializeField] GameObject mainGameHud;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject skillTreeRoot;
    [SerializeField] GameObject upgradeRestartButtonRoot;
    // TEMP: Upgrade 화면 전용 UI 정리가 끝날 때까지 UI/RawImage를 직접 숨긴다.
    [SerializeField] GameObject temporaryUpgradeHiddenRawImage;
    [SerializeField] UnityEngine.UI.Slider staminaBar;
    [SerializeField] TMPro.TextMeshProUGUI staminaText;
    [SerializeField] UnityEngine.UI.Button restartButton;
    [SerializeField] UnityEngine.UI.Button upgradeButton;
    [SerializeField] UnityEngine.UI.Button upgradeRestartButton;
    [SerializeField] UnityEngine.UI.Button endingButton;
    [SerializeField] GameOverDNAReceipt dnaReceipt;
    [SerializeField] AugmentSelectionUI augmentSelectionUI;

    CameraDisplayController m_CameraDisplay;

    void Awake()
    {
        m_CameraDisplay = temporaryUpgradeHiddenRawImage.GetComponent<CameraDisplayController>();
    }

    void OnEnable()
    {
        staminaController.StaminaChanged += HandleStaminaChanged;
        restartButton.onClick.AddListener(HandleRestartClicked);
        upgradeButton.onClick.AddListener(HandleUpgradeClicked);
        upgradeRestartButton.onClick.AddListener(HandleUpgradeRestartClicked);
    }

    void Start()
    {
        endingButton.interactable = GameSceneManager.HasEndingScene;
        HandleStaminaChanged(
            staminaController.CurrentStamina,
            staminaController.CurrentMaxStamina);
    }

    void OnDisable()
    {
        staminaController.StaminaChanged -= HandleStaminaChanged;
        restartButton.onClick.RemoveListener(HandleRestartClicked);
        upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
        upgradeRestartButton.onClick.RemoveListener(HandleUpgradeRestartClicked);
    }

    public void ApplyState(GameFlowState state)
    {
        endingButton.gameObject.SetActive(state == GameFlowState.GameOver
            && ((SaveManager.HasInstance && SaveManager.Instance.EndingUnlocked)
                || (StageManager.HasInstance && StageManager.Instance.HasReachedFinalStage)));

        if (state == GameFlowState.GameOver)
        {
            var wallet = DNAWallet.Instance;
            dnaReceipt.SetAmounts(wallet.CurrentDNA, wallet.RunEarnedDNA);
        }

        mainGameHud.SetActive(state != GameFlowState.Upgrade);
        gameOverPanel.SetActive(state == GameFlowState.GameOver);
        skillTreeRoot.SetActive(state == GameFlowState.Upgrade);
        upgradeRestartButtonRoot.SetActive(state == GameFlowState.Upgrade);
        m_CameraDisplay.SetHiddenByUpgrade(state == GameFlowState.Upgrade);
    }

    public void InitializeSkillTree()
    {
        skillTreeRoot.GetComponentInChildren<SkillTreeUI>(true).Initialize();
    }

    public bool TryShowAugmentSelection(System.Action onCompleted)
    {
        return augmentSelectionUI != null && augmentSelectionUI.TryShow(onCompleted);
    }

    void HandleStaminaChanged(float current, float maximum)
    {
        staminaBar.value = current / maximum;
        staminaText.text = $"{current:F1} / {maximum:0.#}";
    }

    void HandleRestartClicked()
    {
        GameFlowManager.Instance.RestartRun();
    }

    void HandleUpgradeClicked()
    {
        GameFlowManager.Instance.OpenUpgrade();
    }

    void HandleUpgradeRestartClicked()
    {
        GameFlowManager.Instance.RestartRun();
    }

    public void OpenEnding() => GameSceneManager.LoadEnding();
}
