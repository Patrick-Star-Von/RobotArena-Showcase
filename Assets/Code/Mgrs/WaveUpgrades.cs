using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveUpgrades : MonoBehaviour
{
    const int ChoiceCount = 3;
    const int PickCount = 2;

    public readonly struct AppliedUpgrade
    {
        public UpgradeData Data { get; }
        public float Amount { get; }
        public int BeforeWave { get; }
        public IHitEffect HitEffect { get; }

        public AppliedUpgrade(UpgradeData data, float amount, int beforeWave, IHitEffect hitEffect)
        {
            Data = data;
            Amount = amount;
            BeforeWave = beforeWave;
            HitEffect = hitEffect;
        }
    }

    [SerializeField] UpgradePanel panel;
    [SerializeField] BattleResultScreen result;
    [SerializeField] UpgradeData[] upgradePool;

    readonly List<AppliedUpgrade> appliedUpgrades = new();
    public IReadOnlyList<AppliedUpgrade> AppliedUpgrades => appliedUpgrades;

    bool choosing;
    float previousTimeScale;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;

    void OnEnable()
    {
        result.OnShowing += Close;
    }

    void OnDisable()
    {
        if (result != null) result.OnShowing -= Close;
        Close();
    }

    public IEnumerator ChooseAndApply(Player player, int nextWave)
    {
        // 第一帧先让 Player.Start 完成，暂停菜单打开时等它先退出。
        yield return null;
        while (Time.timeScale <= 0f) yield return null;

        var health = player.GetComponent<Health>();
        var options = DrawOptions(health);
        if (options == null) yield break;

        var selected = new List<UpgradeData>(PickCount);
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        choosing = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panel.Show(options, nextWave, PickCount, upgrade => selected.Add(upgrade));

        // 在 Update 之后恢复战斗，点卡的鼠标输入不会顺手触发一次攻击。
        yield return new WaitUntil(() => selected.Count == PickCount || !choosing);
        if (!choosing) yield break;

        foreach (var upgrade in selected)
        {
            float previousHealth = health.currentHealth;
            var hitEffect = Apply(upgrade, player, health);
            float amount = upgrade.Type == UpgradeData.Effect.Heal
                ? health.currentHealth - previousHealth
                : upgrade.Amount;
            appliedUpgrades.Add(new AppliedUpgrade(upgrade, amount, nextWave, hitEffect));
        }
        Close();
    }

    UpgradeData[] DrawOptions(Health health)
    {
        var candidates = new List<UpgradeData>();
        foreach (var upgrade in upgradePool)
        {
            if (upgrade == null || upgrade.Amount <= 0f || candidates.Contains(upgrade))
                continue;
            if (upgrade.Type == UpgradeData.Effect.Heal && health.currentHealth >= health.MaxHealth)
                continue;
            candidates.Add(upgrade);
        }

        if (candidates.Count < ChoiceCount)
        {
            Debug.LogError("强化池至少需要三项可用强化，已跳过本次选卡。", this);
            return null;
        }

        var options = new UpgradeData[ChoiceCount];
        for (int i = 0; i < options.Length; i++)
        {
            int index = Random.Range(0, candidates.Count);
            options[i] = candidates[index];
            candidates.RemoveAt(index);
        }
        return options;
    }

    static IHitEffect Apply(UpgradeData upgrade, Player player, Health health)
    {
        var stats = player.Stats;
        IHitEffect hitEffect = null;
        switch (upgrade.Type)
        {
            case UpgradeData.Effect.Damage:
                stats.AddDamageBonus(upgrade.Amount);
                break;
            case UpgradeData.Effect.MovementSpeed:
                stats.AddMovementSpeedBonus(upgrade.Amount);
                break;
            case UpgradeData.Effect.Knockback:
                stats.AddKnockbackBonus(upgrade.Amount);
                break;
            case UpgradeData.Effect.Heal:
                health.Heal(upgrade.Amount);
                break;
            case UpgradeData.Effect.AttackSpeed:
                stats.AddAttackSpeedBonus(upgrade.Amount);
                break;
            case UpgradeData.Effect.LowHealthDamage:
                hitEffect = new LowHealthBonus(upgrade.Amount);
                break;
            case UpgradeData.Effect.HealOnKill:
                hitEffect = new HealOnKill(upgrade.Amount);
                break;
        }

        if (hitEffect != null) player.GetComponent<PlayerCombat>().AddHitEffect(hitEffect);
        return hitEffect;
    }

    void Close()
    {
        if (!choosing) return;

        choosing = false;
        panel.Hide();
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }
}
