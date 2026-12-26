using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : SingletonMono<PlayerManager>
{
    Player player;
    public Player Player => player;

    protected override void Awake()
    {
        base.Awake();
        player = GameObject.FindAnyObjectByType<Player>();
    }

    void Update()
    {
        
    }
}
