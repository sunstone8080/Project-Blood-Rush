using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance;

    public float masterVol, musicVol = 0f;

    public AudioMixer mainAudioMixer;

    private void Awake()
    {
        // destroy duplicates of this instance, set singleton
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    // functions that options menu calls to set volume values in the audio mixer
    public void SetMasterVolume(float newVolume)
    {
        masterVol = newVolume;
        mainAudioMixer.SetFloat("MasterVol", masterVol);
    }

    public void SetMusicVolume(float newVolume)
    {
        musicVol = newVolume;
        mainAudioMixer.SetFloat("MusicVol", musicVol);
    }
}
