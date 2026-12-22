using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class SimpleSplashOverlay : MonoBehaviour
{
    public float holdSeconds = 2f;
    public float fadeSeconds = 0.6f;
    public GameSettingsLogic settingsLogic;
    public bool playMenuMusicAfter = true;

    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = true;
        group.interactable = true;
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(holdSeconds);

        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            group.alpha = 1f - Mathf.Clamp01(t / fadeSeconds);
            yield return null;
        }

        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        if (playMenuMusicAfter)
        {
            if (settingsLogic == null)
                settingsLogic = FindAnyObjectByType<GameSettingsLogic>();
            if (settingsLogic != null)
                settingsLogic.SetMusicPanel(MusicPanelType.Menu);
        }

        gameObject.SetActive(false);
    }
}