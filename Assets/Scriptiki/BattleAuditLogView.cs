using System.Collections;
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

    [Header("Кнопки листания (стрелочки)")]
    public Button scrollUpButton;
    public Button scrollDownButton;
    public int scrollStep = 2;

    [Header("Поле вывода журнала")]
    public TMP_Text logTmpText;
    public Text legacyLogText;

    [Header("Опционально: внешний ScrollRect (не используется при стрелочках)")]
    public ScrollRect scrollRect;

    [Header("Настройки ленты и окна")]
    public int maxEntries = 60;
    [Tooltip("Сколько строк показывать в окне. 0 = все.")]
    public int visibleLines = 10;
    public bool newestAtBottom = true;
    public bool autoFollowOnNewEntry = true;

    private readonly List<string> entries = new List<string>();
    private int scrollOffset; // 0 = край с актуальными записями, >0 = сдвиг вглубь истории

    private int lastPlayerHp;
    private int lastEnemyHp;
    private int lastPlayerShield;
    private int lastEnemyShield;
    private bool hasSnapshot;
    private bool isExpanded;
    private bool isSubscribed;
    private Coroutine scrollRoutine;

    private void Awake()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (toggleBookButton != null)
        {
            toggleBookButton.onClick.RemoveAllListeners();
            toggleBookButton.onClick.AddListener(ToggleBook);
        }

        if (scrollUpButton != null)
        {
            scrollUpButton.onClick.RemoveAllListeners();
            scrollUpButton.onClick.AddListener(ScrollUp);
        }

        if (scrollDownButton != null)
        {
            scrollDownButton.onClick.RemoveAllListeners();
            scrollDownButton.onClick.AddListener(ScrollDown);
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
        {
            RenderLog();
            ScrollToBottomIfNeeded();
        }
    }

    public void ResetAndCapture()
    {
        entries.Clear();
        scrollOffset = 0;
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

        if (autoFollowOnNewEntry)
            scrollOffset = 0;

        RenderLog();
    }

    // Стрелочка вверх (к более ранним записям при newestAtBottom)
    public void ScrollUp()
    {
        if (visibleLines <= 0 || entries.Count <= visibleLines) return;
        int maxOffset = entries.Count - visibleLines;
        int step = Mathf.Max(1, scrollStep);

        scrollOffset = newestAtBottom
            ? Mathf.Clamp(scrollOffset + step, 0, maxOffset)
            : Mathf.Clamp(scrollOffset - step, 0, maxOffset);

        RenderLog();
    }

    // Стрелочка вниз (к более свежим записям при newestAtBottom)
    public void ScrollDown()
    {
        if (visibleLines <= 0 || entries.Count <= visibleLines) return;
        int maxOffset = entries.Count - visibleLines;
        int step = Mathf.Max(1, scrollStep);

        scrollOffset = newestAtBottom
            ? Mathf.Clamp(scrollOffset - step, 0, maxOffset)
            : Mathf.Clamp(scrollOffset + step, 0, maxOffset);

        RenderLog();
    }

    public void ScrollToLatest()
    {
        scrollOffset = 0;
        RenderLog();
        ScrollToBottomIfNeeded();
    }

    private void RenderLog()
    {
        string text = BuildWindowText();

        if (logTmpText != null)
            logTmpText.text = text;

        if (legacyLogText != null)
            legacyLogText.text = text;

        UpdateArrowButtons();
        ScrollToBottomIfNeeded();
    }

    private void UpdateArrowButtons()
    {
        bool canScroll = visibleLines > 0 && entries.Count > visibleLines;
        int maxOffset = canScroll ? entries.Count - visibleLines : 0;
        int clamped = Mathf.Clamp(scrollOffset, 0, maxOffset);

        bool canGoOlder = canScroll && clamped < maxOffset;
        bool canGoNewer = canScroll && clamped > 0;

        if (scrollUpButton != null)
            scrollUpButton.interactable = newestAtBottom ? canGoOlder : canGoNewer;

        if (scrollDownButton != null)
            scrollDownButton.interactable = newestAtBottom ? canGoNewer : canGoOlder;
    }

    private string BuildWindowText()
    {
        if (entries.Count == 0) return string.Empty;

        if (visibleLines <= 0 || entries.Count <= visibleLines)
            return string.Join("\n", entries);

        int maxOffset = entries.Count - visibleLines;
        int clampedOffset = Mathf.Clamp(scrollOffset, 0, maxOffset);

        List<string> slice = new List<string>(visibleLines + 1);

        if (newestAtBottom)
        {
            int end = entries.Count - clampedOffset;
            int start = Mathf.Max(0, end - visibleLines);

            if (start > 0)
                slice.Add($"<color=#888888>↑ ещё {start} строк</color>");

            for (int i = start; i < end; i++)
                slice.Add(entries[i]);
        }
        else
        {
            int start = clampedOffset;
            int end = Mathf.Min(entries.Count, start + visibleLines);

            for (int i = start; i < end; i++)
                slice.Add(entries[i]);

            int remaining = entries.Count - end;
            if (remaining > 0)
                slice.Add($"<color=#888888>↓ ещё {remaining} строк</color>");
        }

        return string.Join("\n", slice);
    }

    private void ScrollToBottomIfNeeded()
    {
        if (scrollRect == null || !newestAtBottom || !isExpanded || !autoFollowOnNewEntry || scrollOffset != 0)
            return;

        if (!isActiveAndEnabled) return;

        if (scrollRoutine != null)
            StopCoroutine(scrollRoutine);

        scrollRoutine = StartCoroutine(ApplyScrollNextFrame());
    }

    private IEnumerator ApplyScrollNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 0f;
        }
        scrollRoutine = null;
    }
}