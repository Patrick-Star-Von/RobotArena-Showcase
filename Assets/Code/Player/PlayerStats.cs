using UnityEngine;

[DisallowMultipleComponent]
public class PlayerStats : MonoBehaviour
{
    float damageBonus;
    float movementSpeedBonus;
    float knockbackBonus;
    float attackSpeedBonus;

    public float DamageMultiplier => 1f + damageBonus;
    public float MovementSpeedMultiplier => 1f + movementSpeedBonus;
    public float KnockbackMultiplier => 1f + knockbackBonus;
    public float AttackSpeedMultiplier => 1f + attackSpeedBonus;

    public void AddDamageBonus(float bonus) => damageBonus += bonus;
    public void AddMovementSpeedBonus(float bonus) => movementSpeedBonus += bonus;
    public void AddKnockbackBonus(float bonus) => knockbackBonus += bonus;
    public void AddAttackSpeedBonus(float bonus) => attackSpeedBonus += bonus;
}
