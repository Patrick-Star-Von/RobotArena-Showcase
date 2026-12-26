using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EnemyState : IState
{
    protected readonly Enemy enemy;

    protected EnemyState(Enemy enemy)
    {
        this.enemy = enemy;
    }

    public virtual void Enter()
    {
        
    }

    public virtual void Exit()
    {
        
    }

    protected virtual void Update()
    {
        
    }

    void IState.Update()
    {
        Update();
    }
}
