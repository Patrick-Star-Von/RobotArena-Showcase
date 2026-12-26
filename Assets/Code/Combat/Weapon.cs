using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RobotArena
{
    public abstract class Weapon : MonoBehaviour
    {
        public Player owningPlayer;
        protected PlayerCombat playerCombat;
        protected List<Collider> hitBoxes = new();
        protected HashSet<IDamageable> hitTargets = new();  // 防止攻击重复命中同一个敌人
        protected int hitBoxIndex = 0;  // 当前攻击使用的是哪个碰撞器
        [SerializeField] protected AttackData firstAttackData;     // 第一段攻击的数据，因为连招的数据记录在了AttackData中，因此只记录第一段攻击
        public AttackData currentAttackData {get; protected set;}   // 当前执行的这个AttackData
        [SerializeField] RuntimeAnimatorController animationController;
        [SerializeField] BladeTrail bladeTrail;


        public float Duration => currentAttackData.duration;
        public float HitStart => currentAttackData.hitStart;
        public float HitEnd => currentAttackData.hitEnd;
        public float CancelStart => currentAttackData.cancelStart;
        public float Damage => currentAttackData.damage;
        public float AttackTurnMaxDeg => currentAttackData.attackTurnMaxDeg;
        public string AnimState => currentAttackData.animState;
        public RuntimeAnimatorController AnimationController => animationController;

        public void StartTrail() => bladeTrail?.BeginTrail();
        public void StopTrail() => bladeTrail?.EndTrail();
        public abstract void OnEquip(Player player);     // 装备上武器时要做的事情
        public abstract void OnDeequip();

        public abstract void EnableHitBox();    // 仅仅打开hitBoxIndex指定的那个
        public abstract void DisableHitBox();
        public abstract void EnableHitBoxes();
        public abstract void DisableHitBoxes();
        public abstract void SwitchToNextCombo();
        public abstract void ResetToFirstCombo();

        public void DoDamage(IDamageable damageable)
        {
            if (damageable == null || owningPlayer == null || !hitTargets.Add(damageable)) return;

            Vector3 direction = damageable.Position - owningPlayer.transform.position;
            float duration = currentAttackData.hitStunDuration;
            if (duration <= 0f) duration = 0.5f;

            // 硬直期间线性减速到零，平均速度为初速度的一半。
            var stats = owningPlayer.Stats;
            float initialSpeed = 2f * currentAttackData.knockbackDistance * stats.KnockbackMultiplier / duration;
            float damage = Damage * stats.DamageMultiplier;
            playerCombat.ResolveHit(damageable, new DamageInfo(damage, direction, initialSpeed, duration));
        }

        public abstract void AddHitTarget(IDamageable damageable);
        public abstract void ResetHitTarget();
    }

}
