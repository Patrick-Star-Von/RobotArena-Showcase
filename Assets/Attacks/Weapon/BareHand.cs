using System.Collections;
using System.Collections.Generic;
using RobotArena;
using UnityEngine;

public class BareHand : RobotArena.Weapon
{
    [SerializeField] Transform leftHand, rightHand;
    LeftHandHitBox leftHandHitBox;
    RightHandHitBox rightHandHitBox;

    void Start()
    {
        hitBoxes.Add(leftHand.GetComponent<Collider>());
        hitBoxes.Add(rightHand.GetComponent<Collider>());
        DisableHitBoxes();

        SwitchAttack(firstAttackData);
    }

    public override void OnEquip(Player player)
    {
        owningPlayer = player;
        currentAttackData = firstAttackData;
        playerCombat = owningPlayer.GetComponent<PlayerCombat>();
        leftHandHitBox = leftHand.GetComponent<LeftHandHitBox>();
        rightHandHitBox = rightHand.GetComponent<RightHandHitBox>();

        leftHand.SetParent(playerCombat.leftHandSocket);
        rightHand.SetParent(playerCombat.rightHandSocket);

        leftHandHitBox.owner = this;
        rightHandHitBox.owner = this;
    }

    public override void OnDeequip()
    {
        DisableHitBoxes();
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

    public override void AddHitTarget(IDamageable damageable)
    {
        hitTargets.Add(damageable);
    }

    public override void ResetHitTarget()
    {
        hitTargets.Clear();
    }
}
