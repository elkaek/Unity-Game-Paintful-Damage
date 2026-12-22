using System;
using System.Collections;
using UnityEngine;

public enum MusicPanelType
{
    Menu,
    CharSelect,
    Battle,
    Settings
}

public class GameSettingsLogic : MonoBehaviour
{
    private const string MusicKey = "Game_MusicEnabled";

    [Tooltip("AudioSource для фона")]
    public AudioSource musicSource;

    [Header("Музыка по панелям")]
    public AudioClip menuMusic;
    public AudioClip charSelectMusic;
    public AudioClip battleMusic;
    public AudioClip settingsMusic;

    [Header("Настройки переключения треков")]
    public float fadeDuration = 0.35f;
    [Range(0f, 1f)] public float maxVolume = 1f;
    public bool keepPlayingSameClip = true;

    public bool isMusicEnabled { get; private set; }
    public MusicPanelType currentPanel { get; private set; } = MusicPanelType.Menu;

    public event Action<bool> OnMusicStateChanged;

    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (musicSource != null)
        {
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }

        LoadSettings();
    }

    public void LoadSettings()
    {
        int savedMusic = PlayerPrefs.GetInt(MusicKey, 1);
        isMusicEnabled = savedMusic == 1;

        ApplyMusicState();
        OnMusicStateChanged?.Invoke(isMusicEnabled);
    }

    public void SetMusicEnabled(bool enabled)
    {
        isMusicEnabled = enabled;
        PlayerPrefs.SetInt(MusicKey, isMusicEnabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMusicState();
        OnMusicStateChanged?.Invoke(isMusicEnabled);
    }

    public void ToggleMusic()
    {
        SetMusicEnabled(!isMusicEnabled);
    }

    /// <summary>
    /// Вызывай при открытии панели (из контроллера экранов или OnEnable панели).
    /// </summary>
    public void SetMusicPanel(MusicPanelType panel)
    {
        currentPanel = panel;
        AudioClip targetClip = GetClipForPanel(panel);

        if (musicSource == null) return;

        if (targetClip == null)
        {
            musicSource.Stop();
            return;
        }

        if (keepPlayingSameClip && musicSource.clip == targetClip && musicSource.isPlaying)
            return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(SwitchClipRoutine(targetClip));
    }

    // Удобные обёртки, если захочешь вешать прямо на UnityEvent / кнопки
    public void PlayMenuMusic() => SetMusicPanel(MusicPanelType.Menu);
    public void PlayCharSelectMusic() => SetMusicPanel(MusicPanelType.CharSelect);
    public void PlayBattleMusic() => SetMusicPanel(MusicPanelType.Battle);
    public void PlaySettingsMusic() => SetMusicPanel(MusicPanelType.Settings);

    private AudioClip GetClipForPanel(MusicPanelType panel)
    {
        switch (panel)
        {
            case MusicPanelType.Menu: return menuMusic;
            case MusicPanelType.CharSelect: return charSelectMusic;
            case MusicPanelType.Battle: return battleMusic;
            case MusicPanelType.Settings: return settingsMusic;
            default: return menuMusic;
        }
    }

    private void ApplyMusicState()
    {
        if (musicSource == null) return;

        musicSource.mute = !isMusicEnabled;
        musicSource.volume = isMusicEnabled ? maxVolume : 0f;

        if (isMusicEnabled)
        {
            if (musicSource.clip == null)
                musicSource.clip = GetClipForPanel(currentPanel);

            if (musicSource.clip != null && !musicSource.isPlaying)
                musicSource.Play();
        }
    }

    private IEnumerator SwitchClipRoutine(AudioClip nextClip)
    {
        float half = Mathf.Max(0.01f, fadeDuration * 0.5f);
        float startVolume = musicSource.volume;

        if (musicSource.isPlaying && startVolume > 0.001f)
        {
            float t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, t / half);
                yield return null;
            }
        }

        musicSource.clip = nextClip;
        if (isMusicEnabled && nextClip != null)
        {
            musicSource.mute = false;
            musicSource.Play();

            float t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(0f, maxVolume, t / half);
                yield return null;
            }
        }

        musicSource.volume = isMusicEnabled ? maxVolume : 0f;
        fadeRoutine = null;
    }
}