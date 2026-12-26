using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCombatState : EnemyState
{
    public EnemyCombatState(Enemy enemy) : base(enemy)
    {
        
    }

    public override void Enter()
    {
        base.Enter();
        Debug.Log("战斗。");
    }

    protected override void Update()
    {
        
    }
}
