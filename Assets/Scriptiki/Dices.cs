using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DiceSlotData
{
    public int index;
    public int sides; // 6 или 8
    public int currentValue;
    public bool isSelected;
    public bool isRolling;

    [Tooltip("Массив картинок под грани")]
    public Sprite[] faceSpritesPlaceholder;

    public DiceSlotData(int index, int sides)
    {
        this.index = index;
        this.sides = sides;
        this.currentValue = 1;
        this.isSelected = false;
        this.isRolling = false;
        this.faceSpritesPlaceholder = new Sprite[sides];
    }

    public Sprite GetCurrentFacePlaceholder()
    {
        if (faceSpritesPlaceholder == null || faceSpritesPlaceholder.Length == 0)
            return null;

        int faceIndex = Mathf.Clamp(currentValue - 1, 0, faceSpritesPlaceholder.Length - 1);
        return faceSpritesPlaceholder[faceIndex];
    }

    public int RollValue()
    {
        currentValue = UnityEngine.Random.Range(1, sides + 1);
        return currentValue;
    }
}

public class DicePoolController
{
    public const int MaxRerolls = 2;

    public List<DiceSlotData> Dice { get; private set; }
    public int RerollsLeft { get; private set; }

    public DicePoolController()
    {
        Dice = new List<DiceSlotData>
        {
            new DiceSlotData(0, 6),
            new DiceSlotData(1, 6),
            new DiceSlotData(2, 8),
            new DiceSlotData(3, 8)
        };
    }

    public void RollAllForNewTurn()
    {
        RerollsLeft = MaxRerolls;
        foreach (DiceSlotData die in Dice)
        {
            die.isSelected = false;
            die.RollValue();
        }
    }

    public bool ToggleSelect(int diceIndex, int maxAllowed)
    {
        if (diceIndex < 0 || diceIndex >= Dice.Count) return false;

        DiceSlotData die = Dice[diceIndex];
        if (die.isSelected)
        {
            die.isSelected = false;
            return true;
        }

        int selectedCount = 0;
        foreach (DiceSlotData item in Dice)
        {
            if (item.isSelected) selectedCount++;
        }

        if (selectedCount >= maxAllowed) return false;

        die.isSelected = true;
        return true;
    }

    public bool RerollSelected()
    {
        if (RerollsLeft <= 0) return false;

        bool anySelected = false;
        foreach (DiceSlotData die in Dice)
        {
            if (die.isSelected)
            {
                anySelected = true;
                die.RollValue();
                die.isSelected = false;
            }
        }

        if (!anySelected) return false;

        RerollsLeft--;
        return true;
    }

    public List<DiceSlotData> GetSelectedDice()
    {
        List<DiceSlotData> selected = new List<DiceSlotData>();
        foreach (DiceSlotData die in Dice)
        {
            if (die.isSelected) selected.Add(die);
        }
        return selected;
    }
}