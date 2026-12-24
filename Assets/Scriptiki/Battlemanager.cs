using System;
using System.Collections;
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

    [Header("Анимация получения урона")]
    public RectTransform playerCardRect;
    public RectTransform enemyCardRect;
    public float hitDuration = 0.22f;
    public float hitShakeStrength = 14f;
    public float hitTiltAngle = 8f;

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
    public event Action<TurnSide, bool, int, int> OnCardHit;

    private Coroutine playerHitRoutine;
    private Coroutine enemyHitRoutine;

    private Vector2 playerBasePos;
    private Quaternion playerBaseRot;
    private bool playerCached;

    private Vector2 enemyBasePos;
    private Quaternion enemyBaseRot;
    private bool enemyCached;

    private void Awake()
    {
        dicePool = new DicePoolController();
        CacheCardRects();
    }

    private void OnDisable()
    {
        StopHitAnimations();
    }

    public RoundPhase GetPhaseForSide(TurnSide side)
    {
        if (side == TurnSide.Player)
            return currentPhase;

        return currentPhase == RoundPhase.Attack ? RoundPhase.Defense : RoundPhase.Attack;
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

        currentTurn = TurnSide.Player;
        currentPhase = firstPhase;

        StopHitAnimations();
        StartRound();
    }

    public void StartTurn()
    {
        StartRound();
    }

    private void StartRound()
    {
        if (isBattleOver) return;

        currentTurn = TurnSide.Player;
        playerShield = 0;
        enemyShield = 0;

        dicePool.RollAllForNewTurn();
        string phaseName = currentPhase == RoundPhase.Attack ? "Атака" : "Защита";
        OnLogMessage?.Invoke($"Раунд {currentRound}/{MaxRoundsLimit} — твоя фаза: {phaseName} (до {GetMaxSelectable()} куб.)");
        OnBattleUpdated?.Invoke();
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

        List<DiceSlotData> playerPicked = dicePool.GetSelectedDice();
        if (playerPicked.Count == 0) return;

        int playerRerollsSpent = DicePoolController.MaxRerolls - dicePool.RerollsLeft;
        RoundPhase playerPhase = currentPhase;
        RoundPhase enemyPhase = GetPhaseForSide(TurnSide.Enemy);

        // Считаем результат игрока
        CalcResult playerResult = CalculateValue(TurnSide.Player, playerPhase, playerPicked, playerRerollsSpent);

        // Враг сразу бросает кубы и выбирает свои (до 3 на защиту или до 4 на атаку)
        int enemyMaxSelect = enemyPhase == RoundPhase.Attack ? 4 : 3;
        dicePool.RollAllForNewTurn();
        List<DiceSlotData> enemyPicked = PickEnemyDice(enemyMaxSelect, out int enemyRerollsSpent);
        CalcResult enemyResult = CalculateValue(TurnSide.Enemy, enemyPhase, enemyPicked, enemyRerollsSpent);

        // Применяем встречное разрешение: Атака - Защита = Урон
        if (playerPhase == RoundPhase.Attack)
        {
            ResolveClash(
                attacker: TurnSide.Player,
                atk: playerResult,
                defender: TurnSide.Enemy,
                def: enemyResult
            );
        }
        else
        {
            ResolveClash(
                attacker: TurnSide.Enemy,
                atk: enemyResult,
                defender: TurnSide.Player,
                def: playerResult
            );
        }

        // Применяем лечение от баффов
        if (playerResult.heal > 0) HealTarget(TurnSide.Player, playerResult.heal);
        if (enemyResult.heal > 0) HealTarget(TurnSide.Enemy, enemyResult.heal);

        OnBattleUpdated?.Invoke();
        AdvanceRound();
    }

    private struct CalcResult
    {
        public int value;
        public bool ignoreShield;
        public int heal;
    }

    private CalcResult CalculateValue(TurnSide actor, RoundPhase phase, List<DiceSlotData> picked, int rerollsSpent)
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

        CalcResult result = new CalcResult
        {
            value = total,
            ignoreShield = false,
            heal = 0
        };

        if (phase == RoundPhase.Attack)
        {
            if (buff == HeroBuffType.IgnoreShieldOnAllFours && allFours)
                result.ignoreShield = true;

            if (buff == HeroBuffType.DoubleDamageOnPairs && picked.Count >= 2 && hasPair)
                result.value *= 2;

            if (buff == HeroBuffType.FlatBonusOnMaxRoll && maxRolled)
                result.value += 5;

            if (buff == HeroBuffType.LifestealOnThreeDice && picked.Count == 3)
                result.heal = 2;

            if (buff == HeroBuffType.RerollBonusDamage && rerollsSpent == 0)
                result.value += 2;
        }
        else
        {
            if (buff == HeroBuffType.BonusShieldOnEven)
                result.value += evenCount * 3;

            if (buff == HeroBuffType.FlatBonusOnMaxRoll && maxRolled)
                result.value += 5;

            if (buff == HeroBuffType.LifestealOnThreeDice && picked.Count == 3)
                result.heal = 2;
        }

        return result;
    }

    private List<DiceSlotData> PickEnemyDice(int maxSelect, out int rerollsSpent)
    {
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
            die.isSelected = false;

        List<DiceSlotData> sorted = new List<DiceSlotData>(dicePool.Dice);
        sorted.Sort((a, b) => b.currentValue.CompareTo(a.currentValue));

        int limit = Mathf.Min(maxSelect, sorted.Count);
        List<DiceSlotData> picked = new List<DiceSlotData>();
        for (int i = 0; i < limit; i++)
        {
            sorted[i].isSelected = true;
            picked.Add(sorted[i]);
        }

        rerollsSpent = DicePoolController.MaxRerolls - dicePool.RerollsLeft;
        return picked;
    }

    private void ResolveClash(TurnSide attacker, CalcResult atk, TurnSide defender, CalcResult def)
    {
        int attackVal = atk.value;
        int defenseVal = atk.ignoreShield ? 0 : def.value;
        int absorbed = Mathf.Min(attackVal, defenseVal);
        int damageToHP = Mathf.Max(0, attackVal - defenseVal);

        lastAttackValue = attackVal;
        lastDefenseValue = defenseVal;
        lastMaxDamageValue = damageToHP;
        lastSummaryRound = currentRound;

        // Показываем щит на момент столкновения для UI
        if (defender == TurnSide.Enemy)
        {
            enemyShield = Mathf.Max(0, defenseVal - attackVal);
            playerShield = 0;

            int prevHP = enemyHP;
            enemyHP = Mathf.Max(0, enemyHP - damageToHP);
            bool hpDropped = enemyHP < prevHP;

            OnLogMessage?.Invoke($"Атака игрока {attackVal} − Защита врага {defenseVal} = {damageToHP} урона (HP врага: {enemyHP})");
            OnCardHit?.Invoke(TurnSide.Enemy, hpDropped, damageToHP, absorbed);

            if (hpDropped)
                PlayHitShake(TurnSide.Enemy);
        }
        else
        {
            playerShield = Mathf.Max(0, defenseVal - attackVal);
            enemyShield = 0;

            int prevHP = playerHP;
            playerHP = Mathf.Max(0, playerHP - damageToHP);
            bool hpDropped = playerHP < prevHP;

            OnLogMessage?.Invoke($"Атака врага {attackVal} − Защита игрока {defenseVal} = {damageToHP} урона (HP игрока: {playerHP})");
            OnCardHit?.Invoke(TurnSide.Player, hpDropped, damageToHP, absorbed);

            if (hpDropped)
                PlayHitShake(TurnSide.Player);
        }
    }

    private void AdvanceRound()
    {
        if (playerHP <= 0 || enemyHP <= 0)
        {
            isBattleOver = true;
            OnLogMessage?.Invoke(playerHP > 0 ? "Победа игрока!" : "Победа врага!");
            OnBattleUpdated?.Invoke();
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
        currentPhase = currentPhase == RoundPhase.Attack ? RoundPhase.Defense : RoundPhase.Attack;
        StartRound();
    }

    private void CacheCardRects()
    {
        if (playerCardRect != null && !playerCached)
        {
            playerBasePos = playerCardRect.anchoredPosition;
            playerBaseRot = playerCardRect.localRotation;
            playerCached = true;
        }

        if (enemyCardRect != null && !enemyCached)
        {
            enemyBasePos = enemyCardRect.anchoredPosition;
            enemyBaseRot = enemyCardRect.localRotation;
            enemyCached = true;
        }
    }

    private void StopHitAnimations()
    {
        if (playerHitRoutine != null) { StopCoroutine(playerHitRoutine); playerHitRoutine = null; }
        if (enemyHitRoutine != null) { StopCoroutine(enemyHitRoutine); enemyHitRoutine = null; }

        if (playerCardRect != null && playerCached)
        {
            playerCardRect.anchoredPosition = playerBasePos;
            playerCardRect.localRotation = playerBaseRot;
        }

        if (enemyCardRect != null && enemyCached)
        {
            enemyCardRect.anchoredPosition = enemyBasePos;
            enemyCardRect.localRotation = enemyBaseRot;
        }
    }

    private void PlayHitShake(TurnSide target)
    {
        CacheCardRects();

        if (target == TurnSide.Player && playerCardRect != null)
        {
            if (playerHitRoutine != null) StopCoroutine(playerHitRoutine);
            playerHitRoutine = StartCoroutine(ShakeCard(playerCardRect, playerBasePos, playerBaseRot, true));
        }
        else if (target == TurnSide.Enemy && enemyCardRect != null)
        {
            if (enemyHitRoutine != null) StopCoroutine(enemyHitRoutine);
            enemyHitRoutine = StartCoroutine(ShakeCard(enemyCardRect, enemyBasePos, enemyBaseRot, false));
        }
    }

    private IEnumerator ShakeCard(RectTransform rect, Vector2 basePos, Quaternion baseRot, bool isPlayer)
    {
        float t = 0f;
        while (t < hitDuration)
        {
            t += Time.deltaTime;
            float d = 1f - Mathf.Clamp01(t / hitDuration);

            float x = UnityEngine.Random.Range(-1f, 1f) * hitShakeStrength * d;
            float y = UnityEngine.Random.Range(-1f, 1f) * hitShakeStrength * 0.5f * d;
            float angle = UnityEngine.Random.Range(-hitTiltAngle, hitTiltAngle) * d;

            rect.anchoredPosition = basePos + new Vector2(x, y);
            rect.localRotation = baseRot * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }

        rect.anchoredPosition = basePos;
        rect.localRotation = baseRot;

        if (isPlayer) playerHitRoutine = null;
        else enemyHitRoutine = null;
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
}