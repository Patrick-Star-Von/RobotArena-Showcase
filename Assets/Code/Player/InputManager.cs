using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class InputManager : MonoBehaviour
{
    const string BindingPrefsKey = "RobotArena.PlayerBindings";

    PlayerControls controls;
    InputActionRebindingExtensions.RebindingOperation rebind;

    public Vector2 Move => controls.Player.Move.ReadValue<Vector2>();
    public Vector2 Look => controls.Player.MouseMove.ReadValue<Vector2>();
    public bool IsSprinting => controls.Player.Sprint.IsPressed();
    public bool AttackPressed => controls.Player.Attack.WasPressedThisFrame();
    public bool SubAttackPressed => controls.Player.SubAttack.WasPressedThisFrame();
    public bool PausePressed => controls.Player.Esc.WasPressedThisFrame();
    public bool IsRebinding => rebind != null;

    void Awake()
    {
        controls = new PlayerControls();
        string savedBindings = PlayerPrefs.GetString(BindingPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(savedBindings)) return;

        try
        {
            controls.LoadBindingOverridesFromJson(savedBindings);
        }
        catch (ArgumentException)
        {
            controls.RemoveAllBindingOverrides();
            Debug.LogWarning("无法读取按键设置，已使用默认绑定。", this);
        }
    }

    void OnEnable()
    {
        controls.Player.Enable();
    }

    void OnDisable()
    {
        CancelRebind();
        controls.Player.Disable();
    }

    void OnDestroy()
    {
        controls?.Dispose();
    }

    public string GetBindingDisplayString(string actionName, int bindingIndex)
    {
        var action = controls.Player.Get().FindAction(actionName, true);
        return action.GetBindingDisplayString(bindingIndex);
    }

    // 移动方向传组合绑定的子项索引，例如 Move 的上方向是 1。
    public bool StartRebind(string actionName, int bindingIndex, Action<bool> onFinished = null)
    {
        if (!isActiveAndEnabled || IsRebinding) return false;

        var action = controls.Player.Get().FindAction(actionName);
        if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
            return false;

        var binding = action.bindings[bindingIndex];
        if (binding.isComposite || (action.type != InputActionType.Button && !binding.isPartOfComposite))
            return false;

        // 捕获新键时停用游戏动作，避免触发移动或攻击。
        controls.Player.Disable();
        rebind = action.PerformInteractiveRebinding(bindingIndex)
            .WithExpectedControlType("Button")
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsHavingToMatchPath("<Mouse>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(operation => FinishRebind(operation, true, onFinished))
            .OnCancel(operation => FinishRebind(operation, false, onFinished));
        rebind.Start();
        return true;
    }

    public void CancelRebind()
    {
        rebind?.Cancel();
    }

    public void ResetBindings()
    {
        if (IsRebinding) return;
        controls.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(BindingPrefsKey);
        PlayerPrefs.Save();
    }

    void FinishRebind(InputActionRebindingExtensions.RebindingOperation operation,
        bool applied, Action<bool> onFinished)
    {
        operation.Dispose();
        rebind = null;
        if (applied)
        {
            PlayerPrefs.SetString(BindingPrefsKey, controls.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
        if (isActiveAndEnabled) controls.Player.Enable();
        onFinished?.Invoke(applied);
    }
}
