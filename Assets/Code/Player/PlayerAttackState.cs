using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttackState : PlayerState
{
    readonly PlayerCombat combat;
    public float timer {get; private set;}

    public PlayerAttackState(Player player, PlayerCombat combat) : base(player)
    {
        this.combat = combat;
    }

    public override void Enter()
    {
        // Debug.Log("进入attackState");
        player.DoAttack();
        timer = 0f;
    }

    public override void Exit()
    {
        player.EndAttack();
        timer = 0f;
    }

    public override void Update()
    {
        // 和动画使用相同倍率，让 timer 始终以原动画秒数推进。
        timer += Time.deltaTime * combat.AttackPlaybackSpeed;
    }

    public void ResetTimer()
    {
        timer = 0f;
    }
}
