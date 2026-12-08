using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DieSlotView : MonoBehaviour
{
    [Tooltip("Индекс от 0 до 3")]
    public int dieIndex;

    public BattleTurnManager battleManager;

    [Header("Текст и визуал")]

    public TMP_Text tmpValueText;
    public Image backgroundImage;

    [Header("Цвета состояния")]
    public Color normalColor = Color.white;
    public Color selectedColor = Color.yellow;

    private void OnEnable()
    {
        if (battleManager == null)
        {
            battleManager = FindFirstObjectByType<BattleTurnManager>();
        }

        if (battleManager != null)
        {
            battleManager.OnBattleUpdated += RefreshView;
        }

        RefreshView();
    }

    private void OnDisable()
    {
        if (battleManager != null)
        {
            battleManager.OnBattleUpdated -= RefreshView;
        }
    }

    public void RefreshView()
    {
        if (battleManager == null || battleManager.dicePool == null) return;
        if (dieIndex < 0 || dieIndex >= battleManager.dicePool.Dice.Count) return;

        DiceSlotData die = battleManager.dicePool.Dice[dieIndex];
        string label = $"{die.currentValue}\n<size=18>d{die.sides}</size>";

        if (tmpValueText != null)
            tmpValueText.text = label;


        if (backgroundImage != null)
            backgroundImage.color = die.isSelected ? selectedColor : normalColor;
    }
}