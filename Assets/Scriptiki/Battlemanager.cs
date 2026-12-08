using System;
using System.Collections.Generic;
using UnityEngine;

public enum TurnSide
{
    Player,
    Enemy
}

public enum RoundPhase
{
    Attack,
    Defense
}

public class BattleTurnManager : MonoBehaviour
{
    public const int MaxRoundsLimit = 15;

    public HeroCardData playerCard;
    public HeroCardData enemyCard;

    public int playerHP;
    public int playerShield;
    public int enemyHP;
    public int enemyShield;

    public int currentRound { get; private set; } = 1;
    public int completedRounds { get; private set; } = 0;
    public bool isBattleOver { get; private set; } = false;

    public int lastAttackValue { get; private set; } = 0;
    public int lastDefenseValue { get; private set; } = 0;
    public int lastMaxDamageValue { get; private set; } = 0;
    public int lastSummaryRound { get; private set; } = 0;

    public TurnSide currentTurn { get; private set; }
    public RoundPhase currentPhase { get; private set; }
    public DicePoolController dicePool { get; private set; }

    public event Action OnBattleUpdated;
    public event Action<string> OnLogMessage;

    private TurnSide roundStarterSide = TurnSide.Player;

    private void Awake()
    {
        dicePool = new DicePoolController();
    }

    public int GetMaxSelectable()
    {
        return currentPhase == RoundPhase.Attack ? 4 : 3;
    }

    public void BeginMatch(HeroCardData player, HeroCardData enemy, RoundPhase firstPhase = RoundPhase.Attack)
    {
        playerCard = player;
        enemyCard = enemy;

        playerHP = playerCard != null ? playerCard.startHP : 30;
        enemyHP = enemyCard != null ? enemyCard.startHP : 30;

        playerShield = 0;
        enemyShield = 0;

        currentRound = 1;
        completedRounds = 0;
        isBattleOver = false;

        lastAttackValue = 0;
        lastDefenseValue = 0;
        lastMaxDamageValue = 0;
        lastSummaryRound = 0;

        roundStarterSide = TurnSide.Player;
        currentTurn = roundStarterSide;
        currentPhase = firstPhase;

        StartTurn();
    }

    public void StartTurn()
    {
        if (isBattleOver) return;

        playerShield = 0;
        enemyShield = 0;

        dicePool.RollAllForNewTurn();
        OnLogMessage?.Invoke($"Раунд {currentRound}/{MaxRoundsLimit} Ход: {currentTurn} Фаза: {currentPhase}");
        OnBattleUpdated?.Invoke();

        if (currentTurn == TurnSide.Enemy)
        {
            RunEnemyTurn();
        }
    }

    public void SelectDie(int index)
    {
        if (isBattleOver || currentTurn != TurnSide.Player) return;

        if (dicePool.ToggleSelect(index, GetMaxSelectable()))
        {
            OnBattleUpdated?.Invoke();
        }
    }

    public void RerollSelected()
    {
        if (isBattleOver || currentTurn != TurnSide.Player) return;

        if (dicePool.RerollSelected())
        {
            OnBattleUpdated?.Invoke();
        }
    }

    public void ConfirmPlayerTurn()
    {
        if (isBattleOver || currentTurn != TurnSide.Player) return;

        List<DiceSlotData> picked = dicePool.GetSelectedDice();
        if (picked.Count == 0) return;

        int rerollsSpent = DicePoolController.MaxRerolls - dicePool.RerollsLeft;
        ApplyTurnResult(TurnSide.Player, picked, rerollsSpent);
        NextTurn();
    }

    private void RunEnemyTurn()
    {
        if (isBattleOver) return;

        for (int r = 0; r < DicePoolController.MaxRerolls; r++)
        {
            bool hasLow = false;
            foreach (DiceSlotData die in dicePool.Dice)
            {
                die.isSelected = die.currentValue <= 2;
                if (die.isSelected) hasLow = true;
            }

            if (!hasLow) break;
            dicePool.RerollSelected();
        }

        foreach (DiceSlotData die in dicePool.Dice)
        {
            die.isSelected = false;
        }

        List<DiceSlotData> sorted = new List<DiceSlotData>(dicePool.Dice);
        sorted.Sort((a, b) => b.currentValue.CompareTo(a.currentValue));

        int limit = Mathf.Min(GetMaxSelectable(), sorted.Count);
        List<DiceSlotData> picked = new List<DiceSlotData>();
        for (int i = 0; i < limit; i++)
        {
            sorted[i].isSelected = true;
            picked.Add(sorted[i]);
        }

        int rerollsSpent = DicePoolController.MaxRerolls - dicePool.RerollsLeft;
        ApplyTurnResult(TurnSide.Enemy, picked, rerollsSpent);
        NextTurn();
    }

    private void ApplyTurnResult(TurnSide actor, List<DiceSlotData> picked, int rerollsSpent)
    {
        HeroCardData hero = actor == TurnSide.Player ? playerCard : enemyCard;
        HeroBuffType buff = hero != null ? hero.buffType : HeroBuffType.None;

        int total = 0;
        bool allFours = picked.Count > 0;
        bool hasPair = false;
        int evenCount = 0;
        bool maxRolled = false;

        for (int i = 0; i < picked.Count; i++)
        {
            int val = picked[i].currentValue;
            total += val;

            if (val != 4) allFours = false;
            if (val % 2 == 0) evenCount++;
            if (val == picked[i].sides) maxRolled = true;

            for (int j = i + 1; j < picked.Count; j++)
            {
                if (picked[i].currentValue == picked[j].currentValue)
                    hasPair = true;
            }
        }

        bool ignoreShield = false;
        int heal = 0;

        if (currentPhase == RoundPhase.Attack)
        {
            if (buff == HeroBuffType.IgnoreShieldOnAllFours && allFours)
                ignoreShield = true;

            if (buff == HeroBuffType.DoubleDamageOnPairs && picked.Count >= 2 && hasPair)
                total *= 2;

            if (buff == HeroBuffType.FlatBonusOnMaxRoll && maxRolled)
                total += 5;

            if (buff == HeroBuffType.LifestealOnThreeDice && picked.Count == 3)
                heal = 2;

            if (buff == HeroBuffType.RerollBonusDamage && rerollsSpent == 0)
                total += 2;

            int dealt = DealDamage(actor, total, ignoreShield);
            lastAttackValue = total;
            lastDefenseValue = 0;
            lastMaxDamageValue = Mathf.Max(lastMaxDamageValue, dealt);
            lastSummaryRound = currentRound;
        }
        else
        {
            if (buff == HeroBuffType.BonusShieldOnEven)
                total += evenCount * 3;

            if (buff == HeroBuffType.FlatBonusOnMaxRoll && maxRolled)
                total += 5;

            if (buff == HeroBuffType.LifestealOnThreeDice && picked.Count == 3)
                heal = 2;

            GainShield(actor, total);
            lastDefenseValue = total;
            lastAttackValue = 0;
            lastSummaryRound = currentRound;
        }

        if (heal > 0)
        {
            HealTarget(actor, heal);
        }

        OnBattleUpdated?.Invoke();
    }

    private int DealDamage(TurnSide attacker, int dmg, bool ignoreShield)
    {
        if (attacker == TurnSide.Player)
        {
            int rest = dmg;
            if (!ignoreShield && enemyShield > 0)
            {
                int absorbed = Mathf.Min(enemyShield, rest);
                enemyShield -= absorbed;
                rest -= absorbed;
            }
            enemyHP = Mathf.Max(0, enemyHP - rest);
            OnLogMessage?.Invoke($"Игрок нанес {dmg} урона (в HP {rest}, HP врага: {enemyHP}, щит: {enemyShield})");
            return rest;
        }
        else
        {
            int rest = dmg;
            if (!ignoreShield && playerShield > 0)
            {
                int absorbed = Mathf.Min(playerShield, rest);
                playerShield -= absorbed;
                rest -= absorbed;
            }
            playerHP = Mathf.Max(0, playerHP - rest);
            OnLogMessage?.Invoke($"Враг нанес {dmg} урона (в HP {rest}, HP игрока: {playerHP}, щит: {playerShield})");
            return rest;
        }
    }

    private void GainShield(TurnSide target, int amount)
    {
        if (target == TurnSide.Player)
        {
            playerShield += amount;
            OnLogMessage?.Invoke($"Игрок получил +{amount} щита (итого: {playerShield})");
        }
        else
        {
            enemyShield += amount;
            OnLogMessage?.Invoke($"Враг получил +{amount} щита (итого: {enemyShield})");
        }
    }

    private void HealTarget(TurnSide target, int amount)
    {
        if (target == TurnSide.Player)
        {
            int max = playerCard != null ? playerCard.startHP : 30;
            playerHP = Mathf.Min(max, playerHP + amount);
        }
        else
        {
            int max = enemyCard != null ? enemyCard.startHP : 30;
            enemyHP = Mathf.Min(max, enemyHP + amount);
        }
    }

    private void NextTurn()
    {
        if (playerHP <= 0 || enemyHP <= 0)
        {
            isBattleOver = true;
            OnLogMessage?.Invoke(playerHP > 0 ? "Победа игрока!" : "Победа врага!");
            OnBattleUpdated?.Invoke();
            return;
        }

        if (currentTurn == TurnSide.Player)
        {
            currentTurn = TurnSide.Enemy;
            StartTurn();
            return;
        }

        completedRounds = Mathf.Min(MaxRoundsLimit, currentRound);

        if (currentRound >= MaxRoundsLimit)
        {
            isBattleOver = true;
            if (playerHP > enemyHP)
                OnLogMessage?.Invoke("Наконец-то. Победа игрока по HP!");
            else if (enemyHP > playerHP)
                OnLogMessage?.Invoke("Это конец. Победа врага по HP!");
            else
                OnLogMessage?.Invoke("Закончили. Ничья!");

            OnBattleUpdated?.Invoke();
            return;
        }

        currentRound++;
        currentTurn = TurnSide.Player;
        currentPhase = currentPhase == RoundPhase.Attack ? RoundPhase.Defense : RoundPhase.Attack;
        lastMaxDamageValue = 0;

        StartTurn();
    }
}