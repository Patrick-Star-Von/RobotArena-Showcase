using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RobotArena;
using Cinemachine;

public class PlayerCombat : MonoBehaviour
{
    Player player;
    Health attackerHealth;
    CharacterAudio characterAudio;
    readonly IHitResolver baseHitResolver = new BaseHitResolver();
    readonly List<IHitEffect> activeHitEffects = new();
    IHitResolver hitResolver;
    [SerializeField] Weapon defaultWeapon;
    [SerializeField] CinemachineImpulseSource impulseSource;
    [SerializeField, Min(0f)] float shakeIntensity = 0.1f;
    public Weapon currentWeapon{ get; private set;}

    public Transform leftHandSocket;
    public Transform rightHandSocket;

    float attackStartYaw;
    int lastShakeFrame = -1;
    static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
    public float AttackPlaybackSpeed { get; private set; } = 1f;

    void Awake()
    {
        attackerHealth = GetComponent<Health>();
        characterAudio = GetComponent<CharacterAudio>();
        hitResolver = baseHitResolver;
    }

    public bool ResolveHit(IDamageable target, DamageInfo hit)
    {
        Health targetHealth = target as Health;
        float previousHealth = targetHealth != null ? targetHealth.currentHealth : 0f;
        bool killed = hitResolver.Resolve(attackerHealth, target, hit);

        if (targetHealth != null && targetHealth.currentHealth < previousHealth &&
            impulseSource != null && shakeIntensity > 0f && lastShakeFrame != Time.frameCount)
        {
            impulseSource.GenerateImpulseWithForce(shakeIntensity);
            lastShakeFrame = Time.frameCount;
        }

        return killed;
    }

    public void AddHitEffect(IHitEffect effect)
    {
        if (effect == null || activeHitEffects.Contains(effect)) return;
        activeHitEffects.Add(effect);
        RebuildHitResolver();
    }

    public bool RemoveHitEffect(IHitEffect effect)
    {
        if (!activeHitEffects.Remove(effect)) return false;
        RebuildHitResolver();
        return true;
    }

    public bool HasHitEffect(IHitEffect effect) => activeHitEffects.Contains(effect);

    void RebuildHitResolver()
    {
        IHitResolver resolver = baseHitResolver;
        foreach (var effect in activeHitEffects)
            resolver = effect.Wrap(resolver);

        hitResolver = resolver;
    }

    void Start()
    {
        player = GetComponent<Player>();
        currentWeapon = defaultWeapon;
        currentWeapon.OnEquip(player);

        DebugEquipWeapon();
    }

    void Update()
    {
        
    }

    public void HitStart()
    {
        // 攻击被打断后，淡出的动画仍有可能发出事件。
        if (!player.IsAttacking) return;
        currentWeapon.EnableHitBox();
        currentWeapon.StartTrail();
        characterAudio?.PlayAttack(currentWeapon.currentAttackData.attackSound);
    }

    public void HitEnd()
    {
        currentWeapon.DisableHitBox();
        currentWeapon.StopTrail();
        currentWeapon.ResetHitTarget();
    }

    public bool IsAttackFinished(float timer)
    {
        return timer >= currentWeapon.Duration;
    }

    public void EndAttack()
    {
        currentWeapon.DisableHitBoxes();
        currentWeapon.StopTrail();
        currentWeapon.ResetHitTarget();
        currentWeapon.ResetToFirstCombo();
    }

    public void DoAttack()
    {
        attackStartYaw = player.transform.eulerAngles.y;
        AttackPlaybackSpeed = player.Stats.AttackSpeedMultiplier;
        player.animator.SetFloat(AttackSpeed, AttackPlaybackSpeed);
        player.animator.CrossFade(currentWeapon.AnimState, 0.1f, 0, 0f);
    }

    public void DoNextCombo()
    {
        currentWeapon.SwitchToNextCombo();
        DoAttack();
    }

    public bool CanDoNextCombo(float timer)
    {
        return timer >= currentWeapon.currentAttackData.cancelStart && timer <= currentWeapon.currentAttackData.duration;
    }

    public void SwitchWeapon(Weapon newWeapon)
    {
        currentWeapon?.StopTrail();
        if (newWeapon == null)
        {
            currentWeapon = defaultWeapon;
            player.animator.runtimeAnimatorController = defaultWeapon.AnimationController;
        }
        else
        {
            currentWeapon = newWeapon;
            newWeapon.OnEquip(player);
            player.animator.runtimeAnimatorController = currentWeapon.AnimationController;
        }
    }

    public void DebugEquipWeapon()
    {
        GameObject axe = GameObject.Find("Axe");
        SwitchWeapon(axe.GetComponent<Weapon>());
    }

    public bool CanAttackTurn(float timer)
    {
        return timer <= currentWeapon.HitStart;
    }

    public float CorrectYaw(float yaw)
    {
        float deltaYaw = Mathf.DeltaAngle(attackStartYaw, yaw);
        float maxDeg = currentWeapon.AttackTurnMaxDeg;

    return attackStartYaw + Mathf.Clamp(deltaYaw, -maxDeg, maxDeg);
    }
}
