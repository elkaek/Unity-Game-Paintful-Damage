using System;
using UnityEngine;

public enum GameLanguage
{
    RU,
    EN
}

public class GameSettingsLogic : MonoBehaviour
{
    private const string LangKey = "Game_Language";
    private const string MusicKey = "Game_MusicEnabled";

    [Tooltip("AudioSource для фона")]
    public AudioSource musicSource;

    public GameLanguage currentLanguage { get; private set; }
    public bool isMusicEnabled { get; private set; }

    public event Action<GameLanguage> OnLanguageChanged;
    public event Action<bool> OnMusicStateChanged;

    private void Awake()
    {
        LoadSettings();
    }

    public void LoadSettings()
    {
        int savedLang = PlayerPrefs.GetInt(LangKey, 0);
        currentLanguage = savedLang == 1 ? GameLanguage.EN : GameLanguage.RU;

        int savedMusic = PlayerPrefs.GetInt(MusicKey, 1);
        isMusicEnabled = savedMusic == 1;

        ApplyMusicState();
        OnLanguageChanged?.Invoke(currentLanguage);
        OnMusicStateChanged?.Invoke(isMusicEnabled);
    }

    public void SetLanguage(GameLanguage lang)
    {
        currentLanguage = lang;
        PlayerPrefs.SetInt(LangKey, currentLanguage == GameLanguage.EN ? 1 : 0);
        PlayerPrefs.Save();
        OnLanguageChanged?.Invoke(currentLanguage);
    }

    public void ToggleLanguage()
    {
        SetLanguage(currentLanguage == GameLanguage.RU ? GameLanguage.EN : GameLanguage.RU);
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

    private void ApplyMusicState()
    {
        if (musicSource == null) return;

        musicSource.mute = !isMusicEnabled;
        if (isMusicEnabled && musicSource.clip != null && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
    }
}