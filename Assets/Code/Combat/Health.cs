using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] float maxHealth = 100f;

    public float MaxHealth => maxHealth;
    public float currentHealth { get; private set; }
    public Vector3 Position => transform.position;

    public event Action<float, float> OnHealthChanged;
    public event Action<DamageInfo> OnDamaged;
    public event Action<DamageInfo> OnBeenHit;
    public event Action OnDeath;

    void Awake()
    {
        ResetHealth();
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    void Start()
    {
        OnDeath += Die;
    }

    public bool TakeDamage(DamageInfo info)
    {
        if (currentHealth <= 0f || info.damage <= 0f) return false;

        currentHealth = Mathf.Max(0f, currentHealth - info.damage);
        bool killed = currentHealth <= 0f;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnDamaged?.Invoke(info); // 致死一击也需要播放伤害反馈。

        Debug.Log($"{name} 剩余生命值：{currentHealth}");

        if (killed)
        {
            OnDeath?.Invoke();
            return true;
        }

        if (currentHealth > 0f) OnBeenHit?.Invoke(info);
        return false;
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f || currentHealth >= maxHealth) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    void Die()
    {
        Debug.Log($"{name} 死亡");
    }
}
