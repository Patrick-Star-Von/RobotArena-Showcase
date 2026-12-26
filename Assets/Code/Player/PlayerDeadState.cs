using UnityEngine;

public class PlayerDeadState : PlayerState
{
    readonly CharacterController controller;

    public PlayerDeadState(Player player, CharacterController controller) : base(player)
    {
        this.controller = controller;
    }

    public override void Enter()
    {
        controller.enabled = false;
        var animator = player.animator;
        // 失败界面暂停战斗后，倒地动画仍然播放到最后一帧。
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.applyRootMotion = true;
        animator.SetFloat("SpeedParam", 0f);
        animator.CrossFadeInFixedTime("Unarmed-Death1", 0.08f, 0, 0f);
    }
}
