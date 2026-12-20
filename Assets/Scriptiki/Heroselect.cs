using System;
using System.Collections.Generic;
using UnityEngine;

public enum PickSide
{
    Player,
    Enemy
}

public class HeroSelectionLogic : MonoBehaviour
{
    [Tooltip("“ута кидать карты")]
    public List<HeroCardData> availableCards = new List<HeroCardData>();

    public HeroCardData selectedPlayerHero { get; private set; }
    public HeroCardData selectedEnemyHero { get; private set; }

    public event Action<HeroCardData> OnCardHoverEnter;
    public event Action OnCardHoverExit;
    public event Action<PickSide, HeroCardData> OnHeroPicked;

    public void HoverCard(int index)
    {
        if (index < 0 || index >= availableCards.Count) return;
        OnCardHoverEnter?.Invoke(availableCards[index]);
    }

    public void UnhideCard()
    {
        OnCardHoverExit?.Invoke();
    }

    public void PickCard(int index, PickSide side)
    {
        if (index < 0 || index >= availableCards.Count) return;

        HeroCardData card = availableCards[index];
        if (card == null) return;

        if (side == PickSide.Player)
            selectedPlayerHero = card;
        else
            selectedEnemyHero = card;

        OnHeroPicked?.Invoke(side, card);
    }

    public string FormatCardTooltip(HeroCardData card)
    {
        if (card == null) return string.Empty;

        return $"{card.title}\nHP: {card.startHP} | ўит: {card.startShield}\nЅафф: {card.buffDesc}";
    }
}