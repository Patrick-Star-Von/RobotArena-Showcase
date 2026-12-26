using UnityEngine;

[CreateAssetMenu(menuName = "Robot Arena/Upgrade")]
public class UpgradeData : ScriptableObject
{
    public enum Effect { Damage, MovementSpeed, Knockback, Heal, AttackSpeed, LowHealthDamage, HealOnKill }

    [SerializeField] string title;
    [SerializeField] string description;
    [SerializeField] Effect effect;
    [SerializeField, Min(0f), Tooltip("倍率加成填小数，例如 0.2 表示 +20%。回血填写生命值。")]
    float amount;
    [SerializeField] Color accent = Color.white;

    public string Title => title;
    public string Description => description;
    public Effect Type => effect;
    public float Amount => amount;
    public Color Accent => accent;
}
