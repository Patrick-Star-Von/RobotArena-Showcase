using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RunUpgradePage : MonoBehaviour
{
    [SerializeField] WaveUpgrades upgrades;
    [SerializeField] Player player;
    [SerializeField] Text damage;
    [SerializeField] Text attackSpeed;
    [SerializeField] Text movementSpeed;
    [SerializeField] Text knockback;
    [SerializeField] Text lowHealthDamage;
    [SerializeField] Text lowHealthStatus;
    [SerializeField] Text healOnKill;
    [SerializeField] Text pickCount;
    [SerializeField] GameObject emptyHistory;
    [SerializeField] ScrollRect history;
    [SerializeField] RunUpgradeRow rowTemplate;

    const float RowSpacing = 9f;
    readonly List<RunUpgradeRow> rows = new();
    Health health;
    PlayerCombat combat;

    void Awake()
    {
        health = player.GetComponent<Health>();
        combat = player.GetComponent<PlayerCombat>();
    }

    void OnEnable()
    {
        var stats = player.Stats;
        damage.text = FormatBonus(stats.DamageMultiplier - 1f);
        attackSpeed.text = FormatBonus(stats.AttackSpeedMultiplier - 1f);
        movementSpeed.text = FormatBonus(stats.MovementSpeedMultiplier - 1f);
        knockback.text = FormatBonus(stats.KnockbackMultiplier - 1f);

        float lowHealthBonus = 0f;
        float killHealing = 0f;
        var picks = upgrades.AppliedUpgrades;
        emptyHistory.SetActive(picks.Count == 0);
        pickCount.text = $"已选 {picks.Count} 次";
        float rowHeight = rowTemplate.GetComponent<RectTransform>().rect.height;

        for (int i = 0; i < picks.Count; i++)
        {
            var pick = picks[i];
            bool active = pick.HitEffect == null || combat.HasHitEffect(pick.HitEffect);
            if (active && pick.Data.Type == UpgradeData.Effect.LowHealthDamage)
                lowHealthBonus += pick.Amount;
            if (active && pick.Data.Type == UpgradeData.Effect.HealOnKill)
                killHealing += pick.Amount;

            if (i == rows.Count)
                rows.Add(Instantiate(rowTemplate, history.content));
            var row = rows[i];
            row.Bind(pick, active);
            row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -i * (rowHeight + RowSpacing));
            row.gameObject.SetActive(true);
        }

        for (int i = picks.Count; i < rows.Count; i++)
            rows[i].gameObject.SetActive(false);

        lowHealthDamage.text = lowHealthBonus > 0f ? FormatBonus(lowHealthBonus) : "—";
        lowHealthStatus.gameObject.SetActive(lowHealthBonus > 0f);
        lowHealthStatus.text = LowHealthBonus.IsActive(health) ? "生效中" : "半血以下生效";
        healOnKill.text = killHealing > 0f ? $"+{killHealing:0.#}" : "—";
        float contentHeight = picks.Count * rowHeight + Mathf.Max(0, picks.Count - 1) * RowSpacing;
        history.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
        history.StopMovement();
        history.content.anchoredPosition = Vector2.zero;
    }

    static string FormatBonus(float bonus) => $"+{bonus * 100f:0.#}%";
}
