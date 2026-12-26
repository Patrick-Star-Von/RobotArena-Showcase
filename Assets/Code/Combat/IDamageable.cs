using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IDamageable
{
    Vector3 Position { get; }
    // 这一击使目标死亡时返回 true。
    bool TakeDamage(DamageInfo info);
}
