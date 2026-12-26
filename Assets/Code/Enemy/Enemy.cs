using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Rigidbody), typeof(Health))]
public abstract class Enemy : MonoBehaviour
{
    static readonly ProfilerMarker RecycleMarker = new(ProfilerCategory.Scripts, "Enemy.Recycle");
    protected float delta = 0f;
    protected Health health;
    protected CharacterAudio characterAudio;
    protected Animator animator;
    protected Collider collider;
    protected Rigidbody rigidbody;

    [Header("状态")]
    protected EnemyStateMachine stateMachine;
    protected EnemyIdleState idleState;
    protected EnemyCombatState combatState;
    protected EnemyDeadState deadState;

    
    protected float moveSpeed;
    [Header("移动")]
    [SerializeField] protected float walkSpeed = 2f;
    [SerializeField] protected float sprintSpeed = 5f;
    [SerializeField] protected float rotateSpeed = 60f;
    protected float timer = 0f;
    [SerializeField] protected float idleChangeDirTimer = 5f;  // 经过这些时间，AI才会转头走别的路巡逻
    [SerializeField] protected float idleStandTimer = 2f;       // 站着一段时间，才开始巡逻
    [SerializeField] protected float idleWalkDist = 20f;
    protected Quaternion targetRotation;

    [Header("战斗相关")]
    [SerializeField] protected List<EnemyAttackData> attackDatas = new List<EnemyAttackData>();
    [SerializeField] BladeTrail bladeTrail;
    protected int currentAttackIndex = 0;    // 当前使用的AttackData索引
    protected float attackTimer = 0f;       // 敌人播放攻击动画用的计时器，记录攻击动画还有多久
    public float Duration => attackDatas[currentAttackIndex].duration;
    public float HitStartTime => attackDatas[currentAttackIndex].hitStart;
    public float HitEndTime => attackDatas[currentAttackIndex].hitEnd;
    public float CancelStartTime => attackDatas[currentAttackIndex].cancelStart;
    public float Damage => attackDatas[currentAttackIndex].damage;
    public float CoolDown => attackDatas[currentAttackIndex].cooldown;
    public string AnimState => attackDatas[currentAttackIndex].animState;
    
    
    protected bool playerDetected = false;
    protected Transform playerTrans;
    protected Vector3 toPlayerVec;
    [Header("检测玩家相关")]
    [SerializeField] protected float detectRange = 20f;
    [SerializeField] protected float detectHalfAngle = 60f;

    Coroutine recycleRoutine;

    [SerializeField, Min(0f)] float hearingRange = 8f;
    [SerializeField, Min(0.01f)] float dissolveDuration = 0.8f;
    protected abstract string DeathAnimation { get; }
    protected virtual Collider[] CreateAttackHitBoxes() => System.Array.Empty<Collider>();
    static readonly int DissolveAmount = Shader.PropertyToID("_DissolveAmount");
    float deathAnimationDuration;
    Renderer[] dissolveRenderers;
    MaterialPropertyBlock dissolveBlock;
    Player player;
    Collider[] attackHitBoxes;
    Collider activeHitBox;
    int nextAttackIndex;
    protected NavMeshAgent agent;
    NavMeshPath patrolPath;
    protected int coverMask;
    float nextRepathTime;
    const float RepathInterval = 0.15f;

    float beenHitTimer;
    float beenHitDuration;
    Vector3 knockbackVelocity;

    protected virtual void Awake()
    {
        health = GetComponent<Health>();
        characterAudio = GetComponent<CharacterAudio>();
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        // 武器模型与角色蒙皮一起溶解。
        dissolveRenderers = GetComponentsInChildren<Renderer>(true);
        dissolveBlock = new MaterialPropertyBlock();
        collider = GetComponent<Collider>();
        rigidbody = GetComponent<Rigidbody>();
        rigidbody.isKinematic = true;
        agent = GetComponent<NavMeshAgent>();
        patrolPath = new NavMeshPath();
        coverMask = LayerMask.GetMask("Default");
        stateMachine = new EnemyStateMachine();
        idleState = new EnemyIdleState(this);
        combatState = new EnemyCombatState(this);
        deadState = new EnemyDeadState(this);
        stateMachine.ChangeState(idleState);

        attackHitBoxes = CreateAttackHitBoxes();
        foreach (var hitBox in attackHitBoxes)
            hitBox.enabled = false;
    }

    protected virtual void OnEnable()
    {
        health.OnBeenHit += HandleBeenHit;
        health.OnDeath += Die;
    }

    protected virtual void Start()
    {
        player = PlayerManager.Instance.Player;
        playerTrans = player.transform;
        agent.speed = walkSpeed;

        // 从 Animator 当前使用的 Controller 读取一次死亡片段的时长。
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name != DeathAnimation) continue;
            deathAnimationDuration = clip.length;
            break;
        }
        if (deathAnimationDuration <= 0f)
            Debug.LogWarning($"无法在 Animator 中找到死亡动画 {DeathAnimation}。", this);
    }

    public virtual void OnSpawnFromPool()
    {
        Vector3 spawnPosition = transform.position;
        Quaternion spawnRotation = transform.rotation;
        if (recycleRoutine != null)
        {
            StopCoroutine(recycleRoutine);
            recycleRoutine = null;
        }

        health.ResetHealth();
        delta = 0f;
        moveSpeed = 0f;
        timer = 0f;
        attackTimer = 0f;
        currentAttackIndex = 0;
        playerDetected = false;
        toPlayerVec = Vector3.zero;
        targetRotation = transform.rotation;
        stateMachine.ChangeState(idleState);

        player = PlayerManager.Instance.Player;
        playerTrans = player.transform;
        HitEnd();
        foreach (var hitBox in attackHitBoxes)
            hitBox.enabled = false;
        beenHitTimer = 0f;
        beenHitDuration = 0f;
        knockbackVelocity = Vector3.zero;
        nextRepathTime = 0f;
        nextAttackIndex = 0;

        // 清掉上次死亡留下的姿态及 Root Motion，再恢复导航和身体碰撞器。
        agent.enabled = false;
        animator.applyRootMotion = false;
        animator.Rebind();
        animator.SetFloat("SpeedParam", 0f);
        animator.SetFloat("BeenHitX", 0f);
        animator.SetFloat("BeenHitY", 0f);
        animator.Play("Move", 0, 0f);
        animator.Update(0f);
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);

        collider.enabled = true;
        agent.updatePosition = true;
        agent.updateRotation = true;
        agent.enabled = true;
        agent.speed = walkSpeed;
        if (agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = false;
            agent.velocity = Vector3.zero;
        }
        SetDissolve(0f);
    }

    protected virtual void Update()
    {
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        delta = Time.deltaTime;
        if (beenHitTimer > 0f)
        {
            UpdateBeenHit();
            return;
        }
        HandleStateTransitions();

        moveSpeed = agent.isStopped ? 0f : agent.velocity.magnitude;
        animator.SetFloat("SpeedParam", moveSpeed / sprintSpeed, 0.15f, delta);
    }

    void HandleBeenHit(DamageInfo info)
    {
        if (stateMachine.CurrentState == deadState) return;
        if (stateMachine.CurrentState == idleState) stateMachine.ChangeState(combatState);

        // 中断当前攻击，保留剩余冷却，避免淡出的攻击动画重新开启攻击判定。
        HitEnd();
        attackTimer = Mathf.Min(attackTimer, CoolDown);
        beenHitDuration = info.hitStunDuration > 0f ? info.hitStunDuration : 0.5f;
        beenHitTimer = beenHitDuration;
        knockbackVelocity = info.direction * info.knockbackForce;

        if (agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.updateRotation = false;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        moveSpeed = 0f;
        Vector2 dir = info.GetBeenHitDirection(transform);
        animator.SetFloat("SpeedParam", 0f);
        animator.SetFloat("BeenHitX", dir.x);
        animator.SetFloat("BeenHitY", dir.y);
        animator.CrossFadeInFixedTime("BeenHit", 0.05f, 0, 0f);
    }

    void UpdateBeenHit()
    {
        float step = Mathf.Min(delta, beenHitTimer);
        // 与玩家相同的线性减速，移动由导航网格约束。
        float scale = (beenHitTimer - step * 0.5f) / beenHitDuration;
        agent.Move(knockbackVelocity * (scale * step));
        attackTimer = Mathf.Max(0f, attackTimer - step);
        beenHitTimer -= step;
        if (beenHitTimer > 0f) return;

        knockbackVelocity = Vector3.zero;
        animator.CrossFadeInFixedTime("Move", 0.05f);
        // 下一帧由 HandleCombat 根据新的距离决定追击还是原地攻击。
    }

    void Die()
    {
        stateMachine.ChangeState(deadState);
        HitEnd();
        beenHitTimer = 0f;
        knockbackVelocity = Vector3.zero;
        attackTimer = 0f;
        moveSpeed = 0f;

        // 交给死亡动画控制，尸体不再参与导航和避障。
        agent.enabled = false;
        collider.enabled = false;

        animator.applyRootMotion = true;
        animator.CrossFadeInFixedTime(DeathAnimation, 0.1f, 0, 0f);
    }

    void SetDissolve(float amount)
    {
        foreach (var renderer in dissolveRenderers)
        {
            renderer.GetPropertyBlock(dissolveBlock);
            dissolveBlock.SetFloat(DissolveAmount, amount);
            renderer.SetPropertyBlock(dissolveBlock);
        }
    }

    protected virtual IEnumerator WaitForDeathPresentation()
    {
        // 首次从池中取出时，即使在 Start 之前受致死伤害，也先等时长读取完成。
        if (deathAnimationDuration <= 0f) yield return null;
        if (deathAnimationDuration > 0f)
        {
            yield return new WaitForSeconds(deathAnimationDuration);
            // 等实际状态播到最后一帧，避免过渡或帧间误差提前开始溶解。
            var state = animator.GetCurrentAnimatorStateInfo(0);
            while (animator.IsInTransition(0) || (state.IsName(DeathAnimation) && state.normalizedTime < 1f))
            {
                yield return null;
                state = animator.GetCurrentAnimatorStateInfo(0);
            }
        }

        float elapsed = 0f;
        while (elapsed < dissolveDuration)
        {
            SetDissolve(Mathf.Clamp01(elapsed / dissolveDuration));
            yield return null;
            elapsed += Time.deltaTime;
        }
        SetDissolve(1f);
    }

    void HandleMovement()
    {
        timer += delta;
        if (timer >= idleChangeDirTimer)
        {
            timer = 0f;
            agent.ResetPath();
            return;
        }
        if (timer < idleStandTimer || agent.hasPath || agent.pathPending) return;

        // 只选择能走到的巡逻点，跳过场地外和掩体顶部的孤立区域。
        for (int i = 0; i < 8; i++)
        {
            Vector2 offset = Random.insideUnitCircle * idleWalkDist;
            Vector3 point = transform.position + new Vector3(offset.x, 0f, offset.y);
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, agent.areaMask)) continue;
            if (Vector3.Distance(transform.position, hit.position) <= agent.stoppingDistance) continue;
            if (!agent.CalculatePath(hit.position, patrolPath) || patrolPath.status != NavMeshPathStatus.PathComplete) continue;
            if (agent.SetPath(patrolPath)) return;
        }

        timer = 0f;
    }

    void HandleDetection()
    {
        toPlayerVec = playerTrans.position - transform.position;
        float distance = toPlayerVec.magnitude;
        bool canHear = distance <= hearingRange && player.IsSprinting;
        bool canSee = distance <= detectRange && Vector3.Angle(toPlayerVec, transform.forward) < detectHalfAngle;
        playerDetected = canHear || canSee;
    }

    protected virtual void HandleCombat()
    {
        if (attackTimer > 0f)
        {
            attackTimer -= delta;
            if (attackTimer > CoolDown) return;
        }

        toPlayerVec = playerTrans.position - transform.position;
        toPlayerVec.y = 0f;
        float attackRange = attackDatas[nextAttackIndex].attackRange;
        if (toPlayerVec.magnitude >= attackRange || HasCoverBetweenUs())
        {
            ChasePlayer();
            return;
        }

        // 停下后才手动面向玩家，攻击期间锁定朝向。
        agent.isStopped = true;
        agent.updateRotation = false;
        if (toPlayerVec != Vector3.zero)
        {
            targetRotation = Quaternion.LookRotation(toPlayerVec);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * delta);
        }
        if (attackTimer > 0f) return;

        // 每次真正发动攻击时才前进顺序，追击和冷却不消耗招式。
        currentAttackIndex = nextAttackIndex;
        nextAttackIndex = (nextAttackIndex + 1) % attackDatas.Count;
        animator.CrossFadeInFixedTime(AnimState, 0.1f, 0, 0f);
        attackTimer = Duration + CoolDown;
    }

    protected void ChasePlayer()
    {
        if (!agent.isStopped && (agent.pathPending || Time.time < nextRepathTime)) return;

        agent.updateRotation = true;
        agent.speed = sprintSpeed;
        agent.isStopped = false;
        if (!agent.SetDestination(playerTrans.position)) agent.ResetPath();
        nextRepathTime = Time.time + RepathInterval;
    }

    // 检查玩家和攻击之间是否有墙体遮挡
    protected bool HasCoverBetweenUs()
    {
        // Arena 的墙和掩体在 Default 层，忽略武器、拳头等触发器。
        return Physics.Linecast(transform.position + Vector3.up, playerTrans.position + Vector3.up, coverMask, QueryTriggerInteraction.Ignore);
    }

    // 攻击动画事件，可由具体敌人扩展。
    public virtual void HitStart()
    {
        if (!isActiveAndEnabled || stateMachine.CurrentState != combatState || beenHitTimer > 0f || attackTimer <= CoolDown) return;

        int index = attackDatas[currentAttackIndex].hitBoxIndex;
        if (index < 0 || index >= attackHitBoxes.Length) return;

        activeHitBox = attackHitBoxes[index];
        activeHitBox.enabled = true;
        bladeTrail?.BeginTrail();
        characterAudio?.PlayAttack(attackDatas[currentAttackIndex].attackSound);
    }

    public virtual void HitEnd()
    {
        bladeTrail?.EndTrail();
        DisableActiveHitBox();
    }

    void DisableActiveHitBox()
    {
        if (activeHitBox == null) return;
        activeHitBox.enabled = false;
        activeHitBox = null;
    }

    public virtual void CancelStart()
    {
        // 玩家动画中的连招事件，敌人按自己的冷却轮换攻击。
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        // 只认目标玩家的身体，每次攻击命中后关闭碰撞器。
        if (activeHitBox == null || other is not CharacterController || other.transform != playerTrans) return;

        // 只关闭伤害判定，拖尾保持到这一招的动画事件结束。
        DisableActiveHitBox();
        Vector3 direction = playerTrans.position - transform.position;
        EnemyAttackData data = attackDatas[currentAttackIndex];
        other.GetComponentInParent<IDamageable>()?.TakeDamage(new DamageInfo(
            data.damage, direction, data.knockbackForce, data.hitStunDuration));
    }

    protected virtual void OnDisable()
    {
        health.OnBeenHit -= HandleBeenHit;
        health.OnDeath -= Die;
        HitEnd();
    }

    void HandleStateTransitions()
    {
        if (stateMachine.CurrentState == idleState)
        {
            HandleDetection();
            if (!playerDetected)
            {
                HandleMovement();
                return;
            }

            agent.ResetPath();
            stateMachine.ChangeState(combatState);
        }
        if (stateMachine.CurrentState == combatState) HandleCombat();
    }

    public void RecycleAfterDeath(System.Action onRecycled = null)
    {
        if (recycleRoutine == null)
            recycleRoutine = StartCoroutine(ReturnToPool(onRecycled));
    }

    IEnumerator ReturnToPool(System.Action onRecycled)
    {
        yield return WaitForDeathPresentation();
        recycleRoutine = null;
        using (RecycleMarker.Auto())
        {
            if (PoolManager.Instance == null || !PoolManager.Instance.Release(gameObject))
                Destroy(gameObject);
        }
        onRecycled?.Invoke();
    }

    // 波次生成的敌人主动进攻，普通场景敌人仍通过感知进入战斗。
    public virtual void EnterCombat()
    {
        if (stateMachine.CurrentState != idleState) return;
        playerDetected = true;
        stateMachine.ChangeState(combatState);
    }
}
