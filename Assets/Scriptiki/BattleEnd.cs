using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleEndScreenView : MonoBehaviour
{
    public enum LanguageMode
    {
        Auto,
        Russian,
        English
    }

    public BattleTurnManager battleManager;

    [Header("окно завершения боя")]
    public GameObject endPanel;

    [Header("(Победа Поражение Ничья)")]
    public TMP_Text resultTmpText;

    [Header("Навигация")]
    public Button mainMenuButton;
    public Button charSelectButton;

    [Header("панели для перехода")]
    public GameObject battlePanel;
    public GameObject mainMenuPanel;
    public GameObject charSelectPanel;

    [Header("язык")]
    public LanguageMode languageMode = LanguageMode.Auto;

    private bool wasBattleOver;
    private bool isSubscribed;

    private void Awake()
    {
        ResolveReferences();
        BindButtons();
        if (endPanel != null)
            endPanel.SetActive(false);
    }

    private void OnEnable()
    {
        ResolveReferences();
        BindButtons();
        Subscribe();
        SyncWithManager(forceShowIfOver: false);
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void ResolveReferences()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (endPanel != null)
        {
            if (resultTmpText == null)
                resultTmpText = endPanel.GetComponentInChildren<TMP_Text>(true);

            Button[] buttons = endPanel.GetComponentsInChildren<Button>(true);
            foreach (Button btn in buttons)
            {
                string n = btn.name.ToLower();
                if (mainMenuButton == null && (n.Contains("menu") || n.Contains("main")))
                    mainMenuButton = btn;
                else if (charSelectButton == null && (n.Contains("char") || n.Contains("sel") || n.Contains("hero")))
                    charSelectButton = btn;
            }
        }
    }

    private void BindButtons()
    {
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        if (charSelectButton != null)
        {
            charSelectButton.onClick.RemoveAllListeners();
            charSelectButton.onClick.AddListener(GoToCharSelect);
        }
    }

    private void Subscribe()
    {
        if (isSubscribed || battleManager == null) return;

        battleManager.OnBattleUpdated += HandleBattleUpdated;
        battleManager.OnLogMessage += HandleLogMessage;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed || battleManager == null) return;

        battleManager.OnBattleUpdated -= HandleBattleUpdated;
        battleManager.OnLogMessage -= HandleLogMessage;
        isSubscribed = false;
    }

    private void HandleLogMessage(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;

        if (msg.Contains("Победа") || msg.Contains("Луз") || msg.Contains("Ничья"))
        {
            ShowEndScreen();
        }
    }

    private void HandleBattleUpdated()
    {
        SyncWithManager(forceShowIfOver: true);
    }

    private void SyncWithManager(bool forceShowIfOver)
    {
        if (battleManager == null) return;

        bool over = battleManager.isBattleOver || battleManager.playerHP <= 0 || battleManager.enemyHP <= 0;

        if (over && (!wasBattleOver || forceShowIfOver))
        {
            wasBattleOver = true;
            ShowEndScreen();
        }
        else if (!over && wasBattleOver)
        {
            wasBattleOver = false;
            if (endPanel != null)
                endPanel.SetActive(false);
        }
    }

    public void ShowEndScreen()
    {
        ResolveReferences();
        BindButtons();
        UpdateResultText();

        if (endPanel == null)
        {
            Debug.LogWarning("[BattleEndScreenView] Не назначен");
            return;
        }

        endPanel.transform.SetAsLastSibling();
        endPanel.SetActive(true);
    }

    private bool IsRussian()
    {
        if (languageMode == LanguageMode.Russian) return true;
        if (languageMode == LanguageMode.English) return false;

        return Application.systemLanguage == SystemLanguage.Russian;
    }

    private void UpdateResultText()
    {
        bool ru = IsRussian();
        string message;

        int pHp = battleManager != null ? battleManager.playerHP : 0;
        int eHp = battleManager != null ? battleManager.enemyHP : 0;

        if (pHp > eHp)
            message = ru ? "ПОБЕДА!" : "VICTORY!";
        else if (eHp > pHp)
            message = ru ? "ПОРАЖЕНИЕ!" : "LOSE!";
        else
            message = ru ? "НИЧЬЯ!" : "DRAW!";

        if (resultTmpText != null)
        {
            resultTmpText.gameObject.SetActive(true);
            resultTmpText.text = message;
        }
    }

    public void GoToMainMenu()
    {
        if (endPanel != null) endPanel.SetActive(false);
        if (battlePanel != null) battlePanel.SetActive(false);
        if (charSelectPanel != null) charSelectPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void GoToCharSelect()
    {
        if (endPanel != null) endPanel.SetActive(false);
        if (battlePanel != null) battlePanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (charSelectPanel != null) charSelectPanel.SetActive(true);
    }
}