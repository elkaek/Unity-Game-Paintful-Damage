using UnityEngine;

public enum GamePanelId
{
    Menu,
    CharSelect,
    Battle,
    Settings
}

public class GameFlowController : MonoBehaviour
{
    [Header("4 панели")]
    public GameObject menuPanel;
    public GameObject charSelectPanel;
    public GameObject battlePanel;
    public GameObject settingsPanel;

    [Header("готовые лог модули")]
    public HeroSelectionLogic heroSelection;
    public BattleTurnManager battleManager;

    public GamePanelId currentPanel { get; private set; }
    private GamePanelId previousPanel = GamePanelId.Menu;

    private void Start()
    {
        OpenPanel(GamePanelId.Menu);
    }

    public void OpenMenu()
    {
        OpenPanel(GamePanelId.Menu);
    }

    public void OpenCharSelect()
    {
        OpenPanel(GamePanelId.CharSelect);
    }

    public void OpenSettings()
    {
        previousPanel = currentPanel;
        OpenPanel(GamePanelId.Settings);
    }

    public void CloseSettings()
    {
        OpenPanel(previousPanel);
    }

    public void StartBattleFromSelection()
    {
        if (heroSelection == null || battleManager == null) return;
        if (heroSelection.selectedPlayerHero == null || heroSelection.selectedEnemyHero == null) return;

        OpenPanel(GamePanelId.Battle);
        battleManager.BeginMatch(heroSelection.selectedPlayerHero, heroSelection.selectedEnemyHero);
    }

    public void OpenPanel(GamePanelId target)
    {
        currentPanel = target;

        if (menuPanel != null) menuPanel.SetActive(target == GamePanelId.Menu);
        if (charSelectPanel != null) charSelectPanel.SetActive(target == GamePanelId.CharSelect);
        if (battlePanel != null) battlePanel.SetActive(target == GamePanelId.Battle);
        if (settingsPanel != null) settingsPanel.SetActive(target == GamePanelId.Settings);
    }
}
