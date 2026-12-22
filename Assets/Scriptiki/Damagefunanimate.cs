using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class BattleDamagePopupView : MonoBehaviour
{
    [Serializable]
    public struct HeroPopupEntry
    {
        public HeroCardData hero;
        public Sprite popupSprite;
    }

    [Header("Связи с боем")]
    public BattleTurnManager battleManager;
    public TurnSide side = TurnSide.Enemy;

    [Header("Визуал")]
    public Image popupImage;
    public Sprite defaultSprite;
    public List<HeroPopupEntry> heroPopups = new List<HeroPopupEntry>();

    [Header("Тайминги и движение")]
    public float fadeInDuration = 0.12f;
    public float holdDuration = 0.8f;
    public float fadeOutDuration = 0.35f;
    public float floatDistance = 36f;
    public bool useUnscaledTime = false;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    private Vector2 baseAnchoredPos;
    private bool basePosCached;
    private Coroutine animRoutine;

    private int lastTrackedHP = int.MinValue;
    private HeroCardData lastTrackedHero;
    private bool hasSnapshot;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();

        if (popupImage == null)
            popupImage = GetComponent<Image>();

        CacheBasePosition();
        HideImmediate();
    }

    private void OnEnable()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (battleManager != null)
            battleManager.OnBattleUpdated += HandleBattleUpdated;

        SyncSnapshot(triggerIfDropped: false);
    }

    private void OnDisable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated -= HandleBattleUpdated;

        StopAnim();
        HideImmediate();
    }

    private void CacheBasePosition()
    {
        if (rectTransform == null || basePosCached) return;
        baseAnchoredPos = rectTransform.anchoredPosition;
        basePosCached = true;
    }

    private void HideImmediate()
    {
        CacheBasePosition();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (rectTransform != null && basePosCached)
            rectTransform.anchoredPosition = baseAnchoredPos;
    }

    private void StopAnim()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
    }

    private void HandleBattleUpdated()
    {
        SyncSnapshot(triggerIfDropped: true);
    }

    private void SyncSnapshot(bool triggerIfDropped)
    {
        if (battleManager == null) return;

        HeroCardData currentHero = side == TurnSide.Player
            ? battleManager.playerCard
            : battleManager.enemyCard;

        int currentHP = side == TurnSide.Player
            ? battleManager.playerHP
            : battleManager.enemyHP;

        bool heroChanged = currentHero != lastTrackedHero;

        if (!hasSnapshot || heroChanged)
        {
            lastTrackedHero = currentHero;
            lastTrackedHP = currentHP;
            hasSnapshot = true;
            return;
        }

        if (triggerIfDropped && currentHP < lastTrackedHP)
        {
            PlayPopup(currentHero);
        }

        lastTrackedHP = currentHP;
    }

    public void PlayPopup(HeroCardData hero)
    {
        Sprite sprite = ResolveSprite(hero);
        if (popupImage != null && sprite != null)
            popupImage.sprite = sprite;

        CacheBasePosition();
        StopAnim();
        animRoutine = StartCoroutine(PopupRoutine());
    }

    private Sprite ResolveSprite(HeroCardData hero)
    {
        if (hero != null)
        {
            for (int i = 0; i < heroPopups.Count; i++)
            {
                if (heroPopups[i].hero == hero && heroPopups[i].popupSprite != null)
                    return heroPopups[i].popupSprite;
            }
        }

        return defaultSprite;
    }

    private float DeltaTime()
    {
        return useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    private IEnumerator PopupRoutine()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (rectTransform != null && basePosCached)
            rectTransform.anchoredPosition = baseAnchoredPos;

        float t = 0f;
        float inDur = Mathf.Max(0.0001f, fadeInDuration);
        while (t < inDur)
        {
            t += DeltaTime();
            float p = Mathf.Clamp01(t / inDur);
            if (canvasGroup != null) canvasGroup.alpha = p;
            if (rectTransform != null && basePosCached)
                rectTransform.anchoredPosition = baseAnchoredPos + Vector2.up * (floatDistance * 0.25f * p);
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;

        t = 0f;
        while (t < holdDuration)
        {
            t += DeltaTime();
            float p = holdDuration > 0f ? Mathf.Clamp01(t / holdDuration) : 1f;
            if (rectTransform != null && basePosCached)
                rectTransform.anchoredPosition = baseAnchoredPos + Vector2.up * (floatDistance * (0.25f + 0.5f * p));
            yield return null;
        }

        t = 0f;
        float outDur = Mathf.Max(0.0001f, fadeOutDuration);
        while (t < outDur)
        {
            t += DeltaTime();
            float p = Mathf.Clamp01(t / outDur);
            if (canvasGroup != null) canvasGroup.alpha = 1f - p;
            if (rectTransform != null && basePosCached)
                rectTransform.anchoredPosition = baseAnchoredPos + Vector2.up * (floatDistance * (0.75f + 0.25f * p));
            yield return null;
        }

        HideImmediate();
        animRoutine = null;
    }
}