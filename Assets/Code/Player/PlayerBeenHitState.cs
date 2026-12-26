using UnityEngine;

public class PlayerBeenHitState : PlayerState
{
    // 空手和持斧的四向受击动画均为 0.5 秒。
    const float DefaultDuration = 0.5f;
    readonly CharacterController controller;
    DamageInfo hit;
    float duration;
    float timer;

    public bool IsFinished => timer >= duration;

    public PlayerBeenHitState(Player player, CharacterController controller) : base(player)
    {
        this.controller = controller;
    }

    public void SetDamageInfo(DamageInfo info)
    {
        hit = info;
    }

    public override void Enter()
    {
        Debug.Log("Been hit.");
        timer = 0f;
        duration = hit.hitStunDuration > 0f ? hit.hitStunDuration : DefaultDuration;
        Vector2 dir = hit.GetBeenHitDirection(player.transform);
        Animator animator = player.animator;
        animator.SetFloat("SpeedParam", 0f);
        animator.SetFloat("BeenHitX", dir.x);
        animator.SetFloat("BeenHitY", dir.y);
        animator.CrossFadeInFixedTime("BeenHit", 0.05f, 0, 0f);
    }

    public override void Update()
    {
        float step = Mathf.Min(Time.deltaTime, duration - timer);
        if (hit.knockbackForce > 0f && controller.enabled)
        {
            // 击退初速度在硬直期间线性衰减至零，取本帧的平均速度。
            float speed = hit.knockbackForce * (1f - (timer + step * 0.5f) / duration);
            controller.Move(hit.direction * speed * step);
        }
        timer += step;
    }
}
