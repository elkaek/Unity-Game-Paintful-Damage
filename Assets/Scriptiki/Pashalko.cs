using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class EasterButtonPop : MonoBehaviour
{
    public Image targetImage;
    public Sprite firstPhoto;
    public Sprite secondPhoto;

    [Header("Тайминги и догонялки")]
    public float travelTime = 0.85f;
    public float chaseDelay = 0.22f;
    public float offscreenX = 950f;
    public float yOffset = 0f;
    public Vector2 chaseOffset = new Vector2(-140f, 35f);
    public float tilt = 10f;

    Coroutine _routine;
    Image _followerImage;

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Play);
        EnsureFollower();
        SetActiveBoth(false);
    }

    void EnsureFollower()
    {
        if (targetImage == null || _followerImage != null) return;

        var clone = Instantiate(targetImage.gameObject, targetImage.transform.parent);
        clone.name = targetImage.gameObject.name + "_Chase";
        _followerImage = clone.GetComponent<Image>();
    }

    public void Play()
    {
        if (targetImage == null) return;
        EnsureFollower();

        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(RunChase());
    }

    IEnumerator RunChase()
    {
        var rt1 = targetImage.rectTransform;
        var rt2 = _followerImage != null ? _followerImage.rectTransform : null;

        SetActiveBoth(true);
        rt1.SetAsLastSibling();
        if (rt2 != null) rt2.SetAsLastSibling();

        ConfigureImage(targetImage, firstPhoto);
        if (_followerImage != null)
            ConfigureImage(_followerImage, secondPhoto != null ? secondPhoto : firstPhoto);

        Coroutine c1 = StartCoroutine(ChaseLane(targetImage, rt1, Vector2.zero, -1f, 0f));
        Coroutine c2 = null;

        if (_followerImage != null && rt2 != null && secondPhoto != null)
            c2 = StartCoroutine(ChaseLane(_followerImage, rt2, chaseOffset, 1f, chaseDelay));

        yield return c1;
        if (c2 != null) yield return c2;

        ResetTransform(rt1);
        if (rt2 != null) ResetTransform(rt2);
        SetActiveBoth(false);
        _routine = null;
    }

    IEnumerator ChaseLane(Image img, RectTransform rt, Vector2 offset, float dir, float delay)
    {
        img.color = new Color(1f, 1f, 1f, 0f);
        rt.anchoredPosition = new Vector2(-offscreenX + offset.x, yOffset + offset.y);
        rt.localScale = Vector3.one * 0.6f;

        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        img.color = Color.white;
        rt.SetAsLastSibling();

        Vector2 start = new Vector2(-offscreenX + offset.x, yOffset + offset.y);
        Vector2 end = new Vector2(offscreenX + offset.x, yOffset + offset.y);

        float t = 0f;
        float dur = Mathf.Max(0.05f, travelTime);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);

            // Плавный проезд + лёгкий мемный выскок на входе и покачивание
            float eased = p * p * (3f - 2f * p);
            rt.anchoredPosition = Vector2.Lerp(start, end, eased);

            float pop = p < 0.25f
                ? Mathf.LerpUnclamped(0.55f, 1.18f, Mathf.Sin((p / 0.25f) * Mathf.PI * 0.65f))
                : Mathf.Lerp(1.18f, 1f, (p - 0.25f) / 0.75f);

            float wiggle = Mathf.Sin(t * 24f) * (tilt * 0.4f) * dir;
            rt.localScale = Vector3.one * pop;
            rt.localRotation = Quaternion.Euler(0f, 0f, wiggle);

            yield return null;
        }
    }

    void ConfigureImage(Image img, Sprite sprite)
    {
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    void ResetTransform(RectTransform rt)
    {
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = new Vector2(0f, yOffset);
    }

    void SetActiveBoth(bool active)
    {
        if (targetImage != null) targetImage.gameObject.SetActive(active);
        if (_followerImage != null) _followerImage.gameObject.SetActive(active);
    }
}