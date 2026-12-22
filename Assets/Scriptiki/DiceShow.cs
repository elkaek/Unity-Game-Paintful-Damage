using System.Collections;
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

    [Header("Анимация броска / реролла")]
    public RectTransform shakeTarget;
    public float shakeDuration = 0.25f;
    public float shakeStrength = 10f;
    public float tiltAngle = 12f;
    public float flickerInterval = 0.045f;

    private int lastValue = int.MinValue;
    private int lastSides = -1;
    private bool hasSnapshot;

    private Vector2 baseAnchoredPos;
    private Quaternion baseRotation;
    private bool transformCached;
    private Coroutine shakeRoutine;

    private void Awake()
    {
        CacheTransform();
    }

    private void OnEnable()
    {
        CacheTransform();

        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();

        if (battleManager != null)
            battleManager.OnBattleUpdated += RefreshView;

        RefreshView(animateRoll: false);
    }

    private void OnDisable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated -= RefreshView;

        StopShake(resetTransform: true);
    }

    private void CacheTransform()
    {
        if (shakeTarget == null)
            shakeTarget = GetComponent<RectTransform>();

        if (shakeTarget != null && !transformCached)
        {
            baseAnchoredPos = shakeTarget.anchoredPosition;
            baseRotation = shakeTarget.localRotation;
            transformCached = true;
        }
    }

    public void RefreshView()
    {
        RefreshView(animateRoll: true);
    }

    private void RefreshView(bool animateRoll)
    {
        if (battleManager == null || battleManager.dicePool == null) return;
        if (dieIndex < 0 || dieIndex >= battleManager.dicePool.Dice.Count) return;

        DiceSlotData die = battleManager.dicePool.Dice[dieIndex];

        if (backgroundImage != null)
            backgroundImage.color = die.isSelected ? selectedColor : normalColor;

        bool stateChanged = !hasSnapshot
            || die.currentValue != lastValue
            || die.sides != lastSides;

        lastValue = die.currentValue;
        lastSides = die.sides;

        if (animateRoll && hasSnapshot && stateChanged)
        {
            StopShake(resetTransform: true);
            shakeRoutine = StartCoroutine(ShakeDieRoutine(die.currentValue, die.sides));
        }
        else
        {
            hasSnapshot = true;
            SetDieText(die.currentValue, die.sides);
        }
    }

    private void SetDieText(int value, int sides)
    {
        if (tmpValueText != null)
            tmpValueText.text = $"{value}\n<size=18>d{sides}</size>";
    }

    private void StopShake(bool resetTransform)
    {
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            shakeRoutine = null;
        }

        if (resetTransform && transformCached && shakeTarget != null)
        {
            shakeTarget.anchoredPosition = baseAnchoredPos;
            shakeTarget.localRotation = baseRotation;
        }
    }

    private IEnumerator ShakeDieRoutine(int finalValue, int sides)
    {
        CacheTransform();

        float elapsed = 0f;
        float flickerTimer = 0f;
        int maxSides = Mathf.Max(1, sides);

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            flickerTimer -= Time.deltaTime;

            float damping = 1f - Mathf.Clamp01(elapsed / shakeDuration);

            if (transformCached && shakeTarget != null)
            {
                Vector2 offset = new Vector2(
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f)
                ) * (shakeStrength * damping);

                float angle = Random.Range(-tiltAngle, tiltAngle) * damping;
                shakeTarget.anchoredPosition = baseAnchoredPos + offset;
                shakeTarget.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
            }

            if (flickerTimer <= 0f)
            {
                flickerTimer = flickerInterval;
                int fakeValue = Random.Range(1, maxSides + 1);
                SetDieText(fakeValue, sides);
            }

            yield return null;
        }

        if (transformCached && shakeTarget != null)
        {
            shakeTarget.anchoredPosition = baseAnchoredPos;
            shakeTarget.localRotation = baseRotation;
        }

        SetDieText(finalValue, sides);
        hasSnapshot = true;
        shakeRoutine = null;
    }
}