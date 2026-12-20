using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HeroSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public int cardIndex;
    public PickSide side = PickSide.Player;
    public HeroSelectionLogic selectionLogic;

    public TMP_Text labelText;
    public Image portraitImage;

    [Header("÷вета выбора")]
    public Color normalColor = Color.white;
    public Color pickedColor = Color.green;

    private Button button;
    private Image slotBackground;

    private void Awake()
    {
        button = GetComponent<Button>();
        slotBackground = GetComponent<Image>();

        if (selectionLogic == null)
            selectionLogic = FindAnyObjectByType<HeroSelectionLogic>();
    }

    private void OnEnable()
    {
        if (button != null)
            button.onClick.AddListener(HandleClick);

        if (selectionLogic != null)
            selectionLogic.OnHeroPicked += HandleHeroPicked;

        RefreshSlot();
        RefreshColor();
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleClick);

        if (selectionLogic != null)
            selectionLogic.OnHeroPicked -= HandleHeroPicked;
    }

    public void HandleClick()
    {
        if (selectionLogic == null) return;
        selectionLogic.PickCard(cardIndex, side);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectionLogic == null) return;
        selectionLogic.HoverCard(cardIndex);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (selectionLogic == null) return;
        selectionLogic.UnhideCard();
    }

    private void HandleHeroPicked(PickSide pickedSide, HeroCardData pickedCard)
    {
        if (pickedSide != side || slotBackground == null) return;
        RefreshColor();
    }

    private void RefreshColor()
    {
        if (slotBackground == null || selectionLogic == null) return;
        if (cardIndex < 0 || cardIndex >= selectionLogic.availableCards.Count) return;

        HeroCardData selected = side == PickSide.Player
            ? selectionLogic.selectedPlayerHero
            : selectionLogic.selectedEnemyHero;

        slotBackground.color = (selected != null && selectionLogic.availableCards[cardIndex] == selected)
            ? pickedColor
            : normalColor;
    }

    public void RefreshSlot()
    {
        if (selectionLogic == null || selectionLogic.availableCards == null) return;
        if (cardIndex < 0 || cardIndex >= selectionLogic.availableCards.Count) return;

        HeroCardData card = selectionLogic.availableCards[cardIndex];
        if (card == null) return;

        if (labelText != null)
            labelText.text = card.title;

        if (portraitImage != null && card.iconPlaceholder != null)
            portraitImage.sprite = card.iconPlaceholder;
    }
}