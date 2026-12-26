using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/AttackData")]
public class AttackData : ScriptableObject {
    public string animState;        // 要播放的 Animator 状态名
    public AnimationClip clip;
    public AudioClip attackSound;
    public float duration;          // 整招时长（秒）
    public float hitStart, hitEnd;  // 判定窗口
    public float cancelStart;       // 从此刻起可接下一招或闪避
    public float damage;
    [Min(0f)] public float hitStunDuration = 0.5f; // 硬直时间（秒）
    [Min(0f)] public float knockbackDistance;      // 无障碍时的击退距离（米）
    public AttackData nextCombo;    // 连招的下一段，没有则留空
    public int hitBoxIndex;   // 默认为0。用来决定用武器上的哪个碰撞器，比如空手就有左右手两个碰撞器。不过对于剑这类武器，就只有一个，双刀就两个。
    [Range(0f, 60f)]public float attackTurnMaxDeg = 30;  // 攻击转向修正的最大角度

    // 编辑器自动调用的函数
    private void OnValidate()
    {
        if (clip == null) return;
        animState = clip.name;
        duration = clip.length;
        foreach (var e in clip.events)
        {
            if (e.functionName == "HitStart") hitStart = e.time;
            else if (e.functionName == "HitEnd") hitEnd = e.time;
            else if (e.functionName == "CancelStart") cancelStart = e.time;
        }
    }
}
