using System.Collections;
using System.Collections.Generic;
using RobotArena;
using UnityEngine;

public class RightHandHitBox : MonoBehaviour
{
    public Weapon owner;

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player")) return;

        owner.DoDamage(other.GetComponentInParent<IDamageable>());
    }
}
