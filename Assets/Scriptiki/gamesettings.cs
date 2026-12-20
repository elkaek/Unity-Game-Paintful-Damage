using System;
using UnityEngine;

public class GameSettingsLogic : MonoBehaviour
{
    private const string MusicKey = "Game_MusicEnabled";

    [Tooltip("AudioSource для фона")]
    public AudioSource musicSource;

    public bool isMusicEnabled { get; private set; }

    public event Action<bool> OnMusicStateChanged;

    private void Awake()
    {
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