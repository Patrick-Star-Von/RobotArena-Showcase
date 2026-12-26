using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioVolumeSettings : MonoBehaviour
{
    const string MusicKey = "RobotArena.MusicVolume";
    const string SfxKey = "RobotArena.SfxVolume";
    const string MusicParameter = "MusicVolume";
    const string SfxParameter = "SfxVolume";

    [SerializeField] AudioMixer mixer;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] Text musicValue;
    [SerializeField] Text sfxValue;
    [SerializeField] Button resetButton;

    bool dirty;

    void Start()
    {
        float music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        float sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);
        ApplyVolume(MusicParameter, music, musicValue);
        ApplyVolume(SfxParameter, sfx, sfxValue);

        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        resetButton.onClick.AddListener(ResetDefaults);
    }

    public void SetMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        ApplyVolume(MusicParameter, value, musicValue);
        PlayerPrefs.SetFloat(MusicKey, value);
        dirty = true;
    }

    public void SetSfxVolume(float value)
    {
        value = Mathf.Clamp01(value);
        ApplyVolume(SfxParameter, value, sfxValue);
        PlayerPrefs.SetFloat(SfxKey, value);
        dirty = true;
    }

    void ApplyVolume(string parameter, float value, Text label)
    {
        // 滑块用 0~1 的线性音量，AudioMixer 使用分贝。
        float decibels = 20f * Mathf.Log10(Mathf.Max(value, 0.0001f));
        mixer.SetFloat(parameter, decibels);
        label.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    void ResetDefaults()
    {
        musicSlider.SetValueWithoutNotify(1f);
        sfxSlider.SetValueWithoutNotify(1f);
        SetMusicVolume(1f);
        SetSfxVolume(1f);
        Save();
    }

    // 拖动滑块时实时应用；离开设置或游戏退出时才落盘。
    public void Save()
    {
        if (!dirty) return;
        PlayerPrefs.Save();
        dirty = false;
    }

    void OnDisable() => Save();
}
