using UnityEngine;
using UnityEngine.UI;

public class BattleHeroPortraitView : MonoBehaviour
{
    public enum PortraitSide
    {
        Player,
        Enemy
    }

    public BattleTurnManager battleManager;
    public PortraitSide side = PortraitSide.Player;

    [Header("Куда подставлять картинку в бою")]
    public Image portraitImage;

    [Header("Какое поле брать из HeroCardData")]
    public bool useArtwork = true;

    [Header("Заглушка, если картинка не задана")]
    public Sprite fallbackSprite;
    public bool hideIfMissing = false;

    private HeroCardData lastCard;

    private void Awake()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();
    }

    private void OnEnable()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (battleManager != null)
            battleManager.OnBattleUpdated += RefreshPortrait;

        lastCard = null;
        RefreshPortrait();
    }

    private void OnDisable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated -= RefreshPortrait;
    }

    public void RefreshPortrait()
    {
        if (portraitImage == null) return;

        HeroCardData card = GetCurrentCard();
        if (card == null)
        {
            ApplySprite(fallbackSprite);
            lastCard = null;
            return;
        }

        if (card == lastCard && portraitImage.sprite != null)
            return;

        lastCard = card;

        Sprite sprite = useArtwork
            ? (card.artworkPlaceholder != null ? card.artworkPlaceholder : card.iconPlaceholder)
            : (card.iconPlaceholder != null ? card.iconPlaceholder : card.artworkPlaceholder);

        if (sprite == null)
            sprite = fallbackSprite;

        ApplySprite(sprite);
    }

    private HeroCardData GetCurrentCard()
    {
        if (battleManager == null) return null;
        return side == PortraitSide.Player ? battleManager.playerCard : battleManager.enemyCard;
    }

    private void ApplySprite(Sprite sprite)
    {
        portraitImage.sprite = sprite;

        if (hideIfMissing)
            portraitImage.gameObject.SetActive(sprite != null);
    }
}