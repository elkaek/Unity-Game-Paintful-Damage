using System.Collections;
using UnityEngine;

public class PanelMusicTrigger : MonoBehaviour
{
    public GameSettingsLogic settingsLogic;
    public MusicPanelType panelType = MusicPanelType.Menu;

    [Tooltip("Если true, на самом первом кадре сцены не перебивает стартовую музыку")]
    public bool deferOnSceneStart = true;

    private Coroutine pendingApply;

    private void OnEnable()
    {
        if (settingsLogic == null)
            settingsLogic = FindAnyObjectByType<GameSettingsLogic>();

        if (settingsLogic == null) return;

        if (pendingApply != null)
            StopCoroutine(pendingApply);

        if (deferOnSceneStart && Time.frameCount == 0)
            pendingApply = StartCoroutine(ApplyNextFrame());
        else
            settingsLogic.SetMusicPanel(panelType);
    }

    private void OnDisable()
    {
        if (pendingApply != null)
        {
            StopCoroutine(pendingApply);
            pendingApply = null;
        }
    }

    private IEnumerator ApplyNextFrame()
    {
        yield return null;
        pendingApply = null;

        if (isActiveAndEnabled && settingsLogic != null)
            settingsLogic.SetMusicPanel(panelType);
    }
}