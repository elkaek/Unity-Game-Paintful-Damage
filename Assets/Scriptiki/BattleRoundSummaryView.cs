using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleRoundSummaryView : MonoBehaviour
{
    public BattleTurnManager battleManager;

    [Header("Постоянный текст раундов")]
    public TMP_Text roundTmpText;

    [Header("Всплывающий итог раунда")]
    public TMP_Text summaryTmpText;
    public float visibleDuration = 2.2f;

    private int lastShownSummaryRound = -1;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();
    }

    private void OnEnable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated += RefreshView;

        lastShownSummaryRound = -1;
        SetSummaryVisible(false);
        RefreshRoundOnly();
    }

    private void OnDisable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated -= RefreshView;

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
    }

    private void RefreshRoundOnly()
    {
        if (battleManager == null) return;

        string roundText =
            $"Раунд: {battleManager.currentRound}/{BattleTurnManager.MaxRoundsLimit} / Прошло: {battleManager.completedRounds}";

        if (roundTmpText != null) roundTmpText.text = roundText;
    }

    private void RefreshView()
    {
        if (battleManager == null) return;

        RefreshRoundOnly();

        if (battleManager.lastSummaryRound > 0 && battleManager.lastSummaryRound != lastShownSummaryRound)
        {
            lastShownSummaryRound = battleManager.lastSummaryRound;

            string summaryText =
                $"Итог раунда {battleManager.lastSummaryRound}\n" +
                $"Атака: {battleManager.lastAttackValue} / Защита: {battleManager.lastDefenseValue} / Макс. урон: {battleManager.lastMaxDamageValue}";

            ShowSummary(summaryText);
        }
    }

    private void ShowSummary(string message)
    {
        if (summaryTmpText != null) summaryTmpText.text = message;

        SetSummaryVisible(true);

        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(visibleDuration);
        SetSummaryVisible(false);
        hideRoutine = null;
    }

    private void SetSummaryVisible(bool visible)
    {
        if (summaryTmpText != null) summaryTmpText.gameObject.SetActive(visible);
    }
}