using UnityEngine;
using UnityEngine.UI;

public class WaveHUD : MonoBehaviour
{
    [SerializeField] BattleManager battle;
    [SerializeField] GameObject badge;
    [SerializeField] Text waveText;

    Font font;

    void Awake()
    {
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans SC", "SimHei" }, 26);
        if (font != null) waveText.font = font;
    }

    void OnEnable()
    {
        battle.OnWaveStarted += Refresh;
        Refresh(battle.CurrentWave);
    }

    void OnDisable()
    {
        battle.OnWaveStarted -= Refresh;
    }

    void OnDestroy()
    {
        if (font != null) Destroy(font);
    }

    void Refresh(int currentWave)
    {
        badge.SetActive(currentWave > 0);
        if (currentWave > 0)
            waveText.text = $"第 {currentWave} / {battle.TotalWaves} 波";
    }
}
