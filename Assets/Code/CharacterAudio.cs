using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(AudioSource), typeof(Health))]
public class CharacterAudio : MonoBehaviour
{
    [SerializeField] AudioClip[] footsteps;
    [SerializeField] AudioClip[] hitSounds;
    [SerializeField, Range(0f, 1f)] float footstepVolume = 0.25f;
    [SerializeField, Range(0f, 1f)] float attackVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] float hitVolume = 0.5f;

    AudioSource source;
    Health health;
    CharacterController controller;
    NavMeshAgent agent;
    float nextFootstepTime;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        health = GetComponent<Health>();
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
    }

    void OnEnable()
    {
        nextFootstepTime = 0f;
        health.OnDamaged += PlayHit;
    }

    void OnDisable()
    {
        health.OnDamaged -= PlayHit;
        source.Stop();
    }

    // 行走、奔跑动画的左右脚落地事件。
    public void FootL(AnimationEvent footEvent) => PlayFootstep(footEvent);
    public void FootR(AnimationEvent footEvent) => PlayFootstep(footEvent);

    void PlayFootstep(AnimationEvent footEvent)
    {
        if (health.currentHealth <= 0f || Time.timeScale == 0f || Time.time < nextFootstepTime) return;
        // 混合树中的次要动画也可能发出事件，过滤它们和过于接近的重复脚步。
        if (footEvent.isFiredByAnimator && footEvent.animatorClipInfo.weight < 0.45f) return;

        Vector3 velocity = Vector3.zero;
        if (controller != null && controller.enabled)
            velocity = controller.velocity;
        else if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            velocity = agent.velocity;

        velocity.y = 0f;
        if (velocity.sqrMagnitude < 0.04f) return;

        nextFootstepTime = Time.time + 0.12f;
        PlayRandom(footsteps, footstepVolume);
    }

    public void PlayAttack(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip, attackVolume);
    }

    void PlayHit(DamageInfo info)
    {
        PlayRandom(hitSounds, hitVolume);
    }

    void PlayRandom(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;
        var clip = clips[Random.Range(0, clips.Length)];
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}
