using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 抽象类，用来存字段，这样继承他的子类都有这些字段了
public abstract class PlayerState : IState
{
    protected readonly Player player;

    protected PlayerState(Player player)
    {
        this.player = player;    
    }

    public virtual void Enter()
    {
        Debug.Log("父类State");
    }

    public virtual void Exit()
    {
        
    }

    public virtual void Update()
    {
        
    }
}
