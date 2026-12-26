using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(InputManager))]
[RequireComponent(typeof(PlayerStats))]
public class Player : MonoBehaviour
{
    [Header("移动")]
    float moveSpeed = 1f;
    [SerializeField] float walkSpeed = 3f;
    [SerializeField] float sprintSpeed = 6f;
    public bool IsSprinting { get; private set; }
    [SerializeField] float gravity = -9.8f;
    Vector3 moveDir = new Vector3(0, 0, 0);
    Vector3 mouseDir = new Vector3(0, 0, 0);
    CharacterController controller;
    bool pressAttack = false;

    InputManager input;


    [Header("相机")]
    [SerializeField] Transform cameraPivot;
    [SerializeField] float sensitivity = 0.1f;
    [SerializeField] float minPitch = -20f;
    [SerializeField] float maxPitch = 70f;
    [SerializeField] float rotateSpeed = 720f;  // 朝移动方向旋转的速度

    float yaw;
    float pitch = 14.214f;
    


    float delta = 0;
    Vector3 worldMoveDir;

    [Header("战斗")]
    [SerializeField, Min(0f), InspectorName("受击霸体时长（秒）")]
    [Tooltip("从首次受击开始计时。期间仍扣血，但不再触发受击反应，填 0 关闭。")]
    float hitArmorDuration = 0.8f;
    float hitArmorUntil;

    public Animator animator{get; private set;}
    public PlayerStats Stats { get; private set; }
    PlayerCombat playerCombat;
    MyStateMachine stateMachine;
    PlayerMoveState moveState;
    PlayerAttackState attackState;
    PlayerBeenHitState beenHitState;
    PlayerDeadState deadState;
    public bool IsDead => deadState != null && stateMachine.CurrentState == deadState;
    public bool IsAttacking => attackState != null && stateMachine.CurrentState == attackState;
    Health health;
    Vector3 correctionDir = Vector3.zero;  // 修正转向的方向



    void Awake()
    {
        input = GetComponent<InputManager>();
        Stats = GetComponent<PlayerStats>();
        health = GetComponent<Health>();
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        playerCombat = GetComponent<PlayerCombat>();

        stateMachine = new MyStateMachine();
        moveState = new PlayerMoveState(this);
        attackState = new PlayerAttackState(this, playerCombat);
        beenHitState = new PlayerBeenHitState(this, controller);
        deadState = new PlayerDeadState(this, controller);
        stateMachine.ChangeState(moveState);
    }

    void OnEnable()
    {
        if (!IsDead) input.enabled = true;
        health.OnBeenHit += HandleBeenHit;
        health.OnDeath += Die;
    }

    void OnDisable()
    {
        if (input != null) input.enabled = false;
        health.OnBeenHit -= HandleBeenHit;
        health.OnDeath -= Die;
    }

    void Start()
    {
        if (IsDead) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Die()
    {
        if (IsDead) return;
        IsSprinting = false;
        moveSpeed = 0f;
        pressAttack = false;
        // 从攻击状态退出时，由 PlayerAttackState.Exit 关闭武器判定。
        stateMachine.ChangeState(deadState);
        input.enabled = false;
    }

    void HandleBeenHit(DamageInfo info)
    {
        // Health 已完成扣血。只拦截新的受击反应，不延长原有保护时间。
        if (hitArmorDuration > 0f && Time.time < hitArmorUntil) return;
        hitArmorUntil = Time.time + hitArmorDuration;

        IsSprinting = false;
        moveSpeed = 0f;
        beenHitState.SetDamageInfo(info);
        stateMachine.ChangeState(beenHitState);
    }

    void Update()
    {
        if (IsDead || Time.timeScale == 0f) return;
        delta = Time.deltaTime;
        pressAttack = input.AttackPressed;
        HandleCamInput();
        // 让玩家的移动在外面处理，以便允许攻击时转向
        Vector2 moveInput = input.Move;
        moveDir = new Vector3(moveInput.x, 0f, moveInput.y);
        moveDir.Normalize();

        HandleStateTransitions();
        stateMachine.UpdateState();
    }

    void LateUpdate()
    {
        cameraPivot.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    public void HandleMovement()
    {
        // 移动的动画处理
        bool moving = moveDir.magnitude > 0.05f && stateMachine.CurrentState == moveState;
        IsSprinting = moving && input.IsSprinting;
        float speedMultiplier = Stats.MovementSpeedMultiplier;
        moveSpeed = moving ? (IsSprinting ? sprintSpeed : walkSpeed) * speedMultiplier : 0f;
        animator.SetFloat("SpeedParam", moveSpeed / (sprintSpeed * speedMultiplier), 0.15f, delta);
        // 利用相机的朝向改变移动方向的朝向
        worldMoveDir = Quaternion.Euler(0f, yaw, 0f) * moveDir;
        Vector3 move = worldMoveDir * moveSpeed * delta;
        move.y = gravity;
        controller.Move(move);

        HandleCharaRotate();
    }

    public void HandleCharaRotate()
    {
        // 角色跟随移动方向进行转向
        worldMoveDir = Quaternion.Euler(0f, yaw, 0f) * moveDir;
        if (worldMoveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(worldMoveDir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * delta);
        }
    }

    public void HandleCamInput()
    {
        // 相机
        Vector2 mouseInput = input.Look;
        yaw += mouseInput.x * sensitivity;
        pitch -= mouseInput.y * sensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    // 处理角色的攻击修正转向
    void HandleAttackTurn()
    {
        if (!playerCombat.CanAttackTurn(attackState.timer)) return;
        if (moveDir.sqrMagnitude < 0.001f) return;


        correctionDir = Quaternion.Euler(0f, yaw, 0f) * moveDir;
        Quaternion target = Quaternion.LookRotation(correctionDir);
        float correctedYaw = playerCombat.CorrectYaw(target.eulerAngles.y);
        target = Quaternion.Euler(0f, correctedYaw, 0f);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, rotateSpeed * delta);
    }


    public void EnterAttackState()
    {
        if (stateMachine.CurrentState == moveState) stateMachine.ChangeState(attackState);
    }

    public void EnterMoveState()
    {
        if (IsDead) return;
        stateMachine.ChangeState(moveState);
    }

    // Move作为所有状态的“中转站”
    void HandleStateTransitions()
    {
        if (stateMachine.CurrentState == moveState)
        {
            HandleMovement();
            if (pressAttack) stateMachine.ChangeState(attackState);
        }
        else if (stateMachine.CurrentState == attackState)
        {
            HandleAttackTurn();
            if (playerCombat.IsAttackFinished(attackState.timer)) stateMachine.ChangeState(moveState);
            else if (pressAttack)
            {
                if (playerCombat.CanDoNextCombo(attackState.timer))
                {
                    playerCombat.DoNextCombo();
                    attackState.ResetTimer();
                }
            }
        }
        else if (stateMachine.CurrentState == beenHitState && beenHitState.IsFinished && health.currentHealth > 0f)
        {
            animator.CrossFadeInFixedTime("Move", 0.05f);
            EnterMoveState();
        }
    }

    public void DoAttack()
    {
        IsSprinting = false;
        playerCombat.DoAttack();
    }

    public void EndAttack()
    {
        playerCombat.EndAttack();
    }
}
