using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Axe : RobotArena.Weapon
{
    Transform axe;

    void Start()
    {
        axe = GetComponentInChildren<Transform>();
        hitBoxes.Add(GetComponent<Collider>());
        DisableHitBoxes();

        SwitchAttack(firstAttackData);
    }

    public override void OnEquip(Player player)
    {
        owningPlayer = player;
        currentAttackData = firstAttackData;
        playerCombat = owningPlayer.GetComponent<PlayerCombat>();

        transform.position = playerCombat.rightHandSocket.position;
        transform.SetParent(playerCombat.rightHandSocket);
    }

    public override void OnDeequip()
    {
        transform.SetParent(null);
    }

    void SwitchAttack(AttackData attackData)
    {
        currentAttackData = attackData;
        hitBoxIndex = attackData.hitBoxIndex;
    }

    public override void EnableHitBox()
    {
        hitBoxes[hitBoxIndex].enabled = true;
    }

    public override void DisableHitBox()
    {
        hitBoxes[hitBoxIndex].enabled = false;
    }

    public override void DisableHitBoxes()
    {
        foreach (var hb in hitBoxes)
        {
            hb.enabled = false;
        }
    }

    public override void EnableHitBoxes()
    {
        foreach (var hb in hitBoxes)
        {
            hb.enabled = true;
        }
    }

    public override void SwitchToNextCombo()
    {
        currentAttackData = currentAttackData.nextCombo;
        hitBoxIndex = currentAttackData.hitBoxIndex;
    }

    public override void ResetToFirstCombo()
    {
        currentAttackData = firstAttackData;
        hitBoxIndex = currentAttackData.hitBoxIndex;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player")) return;

        DoDamage(other.GetComponentInParent<IDamageable>());
    }

    public override void AddHitTarget(IDamageable damageable)
    {
        hitTargets.Add(damageable);
    }

    public override void ResetHitTarget()
    {
        hitTargets.Clear();
    }
}
