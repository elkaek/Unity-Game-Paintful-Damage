using System.Collections;
using TMPro;
using UnityEngine;

public class HeroBuffBannerView : MonoBehaviour
{
    public HeroSelectionLogic selectionLogic;

    [Header("Плашка описания баффа игрока")]
    public GameObject bannerPanel;
    public TMP_Text titleText;
    public TMP_Text buffDescriptionText;

    [Header("Анимация появления")]
    public float showDuration = 0.22f;
    public float startScale = 0.9f;

    [Header("Опционально: формат текста")]
    public string buffPrefix = "Бафф: ";
    public bool hideWhenEmpty = true;

    private CanvasGroup canvasGroup;
    private RectTransform bannerRect;
    private Coroutine animRoutine;

    private void Awake()
    {
        if (selectionLogic == null)
            selectionLogic = FindAnyObjectByType<HeroSelectionLogic>();

        CacheBannerComponents();
        HideBannerImmediate();
    }

    private void OnEnable()
    {
        if (selectionLogic == null)
            selectionLogic = FindAnyObjectByType<HeroSelectionLogic>();

        CacheBannerComponents();

        if (selectionLogic != null)
            selectionLogic.OnHeroPicked += HandleHeroPicked;

        if (selectionLogic != null && selectionLogic.selectedPlayerHero != null)
            ShowBanner(selectionLogic.selectedPlayerHero);
        else
            HideBannerImmediate();
    }

    private void OnDisable()
    {
        if (selectionLogic != null)
            selectionLogic.OnHeroPicked -= HandleHeroPicked;

        StopAnim();
    }

    private void CacheBannerComponents()
    {
        if (bannerPanel == null) return;

        bannerRect = bannerPanel.GetComponent<RectTransform>();
        canvasGroup = bannerPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = bannerPanel.AddComponent<CanvasGroup>();
    }

    private void HandleHeroPicked(PickSide side, HeroCardData card)
    {
        if (side != PickSide.Player) return;

        if (card == null)
        {
            HideBannerImmediate();
            return;
        }

        ShowBanner(card);
    }

    public void ShowBanner(HeroCardData card)
    {
        if (card == null)
        {
            HideBannerImmediate();
            return;
        }

        string desc = string.IsNullOrWhiteSpace(card.buffDesc) ? "Без баффа" : card.buffDesc;

        if (hideWhenEmpty && string.IsNullOrWhiteSpace(card.buffDesc))
        {
            HideBannerImmediate();
            return;
        }

        if (titleText != null)
            titleText.text = card.title;

        if (buffDescriptionText != null)
            buffDescriptionText.text = $"{buffPrefix}{desc}";

        if (bannerPanel == null) return;

        CacheBannerComponents();
        bannerPanel.SetActive(true);

        StopAnim();
        animRoutine = StartCoroutine(AnimateShow());
    }

    public void HideBannerImmediate()
    {
        StopAnim();
        if (bannerPanel != null)
            bannerPanel.SetActive(false);
    }

    private void StopAnim()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
    }

    private IEnumerator AnimateShow()
    {
        float time = 0f;
        Vector3 fromScale = Vector3.one * startScale;
        Vector3 toScale = Vector3.one;

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (bannerRect != null) bannerRect.localScale = fromScale;

        while (time < showDuration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / showDuration);
            // Мягкое замедление к концу
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (canvasGroup != null)
                canvasGroup.alpha = ease;

            if (bannerRect != null)
                bannerRect.localScale = Vector3.LerpUnclamped(fromScale, toScale, ease);

            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (bannerRect != null) bannerRect.localScale = toScale;
        animRoutine = null;
    }
}