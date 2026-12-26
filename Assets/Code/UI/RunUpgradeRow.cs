using UnityEngine;
using UnityEngine.UI;

public class RunUpgradeRow : MonoBehaviour
{
    [SerializeField] Image accent;
    [SerializeField] Text title;
    [SerializeField] Text details;
    [SerializeField] Text timing;

    public void Bind(WaveUpgrades.AppliedUpgrade pick, bool active)
    {
        var data = pick.Data;
        accent.color = data.Accent;
        title.text = data.Title;
        timing.text = pick.BeforeWave == 1 ? "开局" : $"第 {pick.BeforeWave} 波前";
        details.text = data.Type switch
        {
            UpgradeData.Effect.Heal => $"已回复 {pick.Amount:0.#} 点生命",
            UpgradeData.Effect.HealOnKill => $"每次击杀回复 {pick.Amount:0.#} 点生命",
            UpgradeData.Effect.LowHealthDamage => $"半血以下伤害 +{pick.Amount * 100f:0.#}%",
            _ => $"{data.Description} +{pick.Amount * 100f:0.#}%"
        };
        if (!active) details.text += "（已移除）";
    }
}
