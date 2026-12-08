using UnityEngine;

public enum HeroBuffType
{
    None,
    IgnoreShieldOnAllFours,
    DoubleDamageOnPairs,
    BonusShieldOnEven,
    FlatBonusOnMaxRoll,
    LifestealOnThreeDice,
    RerollBonusDamage
}

[CreateAssetMenu(fileName = "HeroCard", menuName = "Card Data")]
public class HeroCardData : ScriptableObject
{
    public string id;

    [Header("Стартовые статы")]
    public int startHP = 30;
    public int startShield = 0;
    public HeroBuffType buffType;

    [Header("на потом")]
    public Sprite iconPlaceholder;
    public Sprite artworkPlaceholder;

    [Header("Тексты (RU / EN)")]
    public string titleRU;
    public string titleEN;
    [TextArea] public string buffDescRU;
    [TextArea] public string buffDescEN;
}