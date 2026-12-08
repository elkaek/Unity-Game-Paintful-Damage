using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleAuditLogView : MonoBehaviour
{
    public BattleTurnManager battleManager;

    [Header("Выдвижная книжка аудита")]
    public GameObject bookPanel;
    public Button toggleBookButton;
    public bool startExpanded = false;

    [Header("Поле вывода журнала")]
    public TMP_Text logTmpText;
    public Text legacyLogText;

    [Header("Опционально: автопрокрутка вниз")]
    public ScrollRect scrollRect;

    [Header("Настройки ленты")]
    public int maxEntries = 30;
    public bool newestAtBottom = true;

    private readonly List<string> entries = new List<string>();
    private int lastPlayerHp;
    private int lastEnemyHp;
    private int lastPlayerShield;
    private int lastEnemyShield;
    private bool hasSnapshot;
    private bool isExpanded;
    private bool isSubscribed;

    private void Awake()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (toggleBookButton != null)
        {
            toggleBookButton.onClick.RemoveAllListeners();
            toggleBookButton.onClick.AddListener(ToggleBook);
        }

        SetExpanded(startExpanded);
    }

    private void OnEnable()
    {
        TrySubscribe();
        ResetAndCapture();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void TrySubscribe()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (isSubscribed || battleManager == null) return;

        battleManager.OnBattleUpdated += HandleBattleUpdated;
        battleManager.OnLogMessage += HandleRawLogMessage;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed || battleManager == null) return;

        battleManager.OnBattleUpdated -= HandleBattleUpdated;
        battleManager.OnLogMessage -= HandleRawLogMessage;
        isSubscribed = false;
    }

    public void ToggleBook()
    {
        SetExpanded(!isExpanded);
    }

    public void SetExpanded(bool expanded)
    {
        isExpanded = expanded;
        if (bookPanel != null)
            bookPanel.SetActive(isExpanded);

        if (isExpanded)
            ScrollToBottomIfNeeded();
    }

    public void ResetAndCapture()
    {
        entries.Clear();
        hasSnapshot = false;

        if (battleManager == null)
        {
            RenderLog();
            return;
        }

        lastPlayerHp = battleManager.playerHP;
        lastEnemyHp = battleManager.enemyHP;
        lastPlayerShield = battleManager.playerShield;
        lastEnemyShield = battleManager.enemyShield;
        hasSnapshot = true;

        AppendEntry($"Старт боя (Р{battleManager.currentRound}/{BattleTurnManager.MaxRoundsLimit}): Игрок {lastPlayerHp} HP — Враг {lastEnemyHp} HP");
    }

    private void HandleRawLogMessage(string message)
    {
        TrySubscribe();
        if (string.IsNullOrWhiteSpace(message)) return;
        if (message.StartsWith("Раунд ")) return;

        AppendEntry(message);
    }

    private void HandleBattleUpdated()
    {
        TrySubscribe();
        if (battleManager == null) return;

        if (!hasSnapshot)
        {
            ResetAndCapture();
            return;
        }

        int pHp = battleManager.playerHP;
        int eHp = battleManager.enemyHP;
        int pShield = battleManager.playerShield;
        int eShield = battleManager.enemyShield;

        int dPlayerHp = pHp - lastPlayerHp;
        int dEnemyHp = eHp - lastEnemyHp;
        int dPlayerShield = pShield - lastPlayerShield;
        int dEnemyShield = eShield - lastEnemyShield;

        if (dPlayerHp != 0 || dEnemyHp != 0 || dPlayerShield != 0 || dEnemyShield != 0)
        {
            string deltaLine =
                $"Р{battleManager.currentRound}: " +
                $"Игрок {pHp} HP ({FormatDelta(dPlayerHp)}, щит {pShield}) | " +
                $"Враг {eHp} HP ({FormatDelta(dEnemyHp)}, щит {eShield})";

            AppendEntry(deltaLine);
        }

        if (battleManager.isBattleOver)
        {
            AppendEntry($"Конец матча: раундов {battleManager.completedRounds}/{BattleTurnManager.MaxRoundsLimit} | Игрок {pHp} — Враг {eHp}");
        }

        lastPlayerHp = pHp;
        lastEnemyHp = eHp;
        lastPlayerShield = pShield;
        lastEnemyShield = eShield;
    }

    private string FormatDelta(int delta)
    {
        return delta >= 0 ? $"+{delta}" : delta.ToString();
    }

    private void AppendEntry(string line)
    {
        if (newestAtBottom)
        {
            entries.Add(line);
            if (entries.Count > maxEntries)
                entries.RemoveAt(0);
        }
        else
        {
            entries.Insert(0, line);
            if (entries.Count > maxEntries)
                entries.RemoveAt(entries.Count - 1);
        }

        RenderLog();
    }

    private void RenderLog()
    {
        string text = string.Join("\n", entries);

        if (logTmpText != null)
            logTmpText.text = text;

        if (legacyLogText != null)
            legacyLogText.text = text;

        ScrollToBottomIfNeeded();
    }

    private void ScrollToBottomIfNeeded()
    {
        if (scrollRect != null && newestAtBottom && isExpanded)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}