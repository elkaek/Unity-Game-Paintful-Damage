using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleCardCornerHpView : MonoBehaviour
{
    public BattleTurnManager battleManager;
    public PickSide side = PickSide.Player;

    public TMP_Text tmpHpText;
    public string prefix = "HP: ";

    private void Awake()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleTurnManager>();
    }

    private void OnEnable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated += RefreshHp;

        RefreshHp();
    }

    private void OnDisable()
    {
        if (battleManager != null)
            battleManager.OnBattleUpdated -= RefreshHp;
    }

    public void RefreshHp()
    {
        if (battleManager == null) return;

        int currentHp = side == PickSide.Player ? battleManager.playerHP : battleManager.enemyHP;
        string result = $"{prefix}{currentHp}";

        if (tmpHpText != null)
            tmpHpText.text = result;
    }
}