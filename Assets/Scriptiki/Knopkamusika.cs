using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MusicToggleButtonView : MonoBehaviour
{
    public GameSettingsLogic settingsLogic;

    [Header("Текстbr")]
    public TMP_Text labelText;
    public string onText = "Музыка: ВКЛ";
    public string offText = "Музыка: ВЫКЛ";

    [Header("иконка/цвет")]
    public Image targetImage;
    public Sprite musicOnSprite;
    public Sprite musicOffSprite;
    public Color onColor = Color.white;
    public Color offColor = new Color(0.65f, 0.65f, 0.65f, 1f);

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (settingsLogic == null)
            settingsLogic = FindAnyObjectByType<GameSettingsLogic>();
    }

    private void OnEnable()
    {
        if (settingsLogic == null)
            settingsLogic = FindAnyObjectByType<GameSettingsLogic>();

        if (button != null)
            button.onClick.AddListener(OnButtonClicked);

        if (settingsLogic != null)
        {
            settingsLogic.OnMusicStateChanged += RefreshView;
            RefreshView(settingsLogic.isMusicEnabled);
        }
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(OnButtonClicked);

        if (settingsLogic != null)
            settingsLogic.OnMusicStateChanged -= RefreshView;
    }

    private void OnButtonClicked()
    {
        if (settingsLogic == null) return;
        settingsLogic.ToggleMusic();
    }

    private void RefreshView(bool enabled)
    {
        if (labelText != null)
            labelText.text = enabled ? onText : offText;

        if (targetImage != null)
        {
            if (enabled && musicOnSprite != null) targetImage.sprite = musicOnSprite;
            else if (!enabled && musicOffSprite != null) targetImage.sprite = musicOffSprite;

            targetImage.color = enabled ? onColor : offColor;
        }
    }
}