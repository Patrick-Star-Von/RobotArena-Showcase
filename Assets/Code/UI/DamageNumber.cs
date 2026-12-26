using MoreMountains.Feedbacks;
using UnityEngine;

public class DamageNumber : MMFloatingText
{
    [SerializeField] TextMesh shadow;
    [SerializeField, Min(0.01f)] float lifetime = 0.7f;
    [SerializeField, Min(0f)] float riseHeight = 0.85f;
    [SerializeField] AnimationCurve rise = new(
        new Keyframe(0f, 0f, 0f, 2.4f), new Keyframe(1f, 1f, 0.3f, 0f));
    [SerializeField] AnimationCurve scale = new(
        new Keyframe(0f, 0.45f), new Keyframe(0.14f, 1.25f),
        new Keyframe(0.32f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.75f));
    [SerializeField] AnimationCurve opacity = new(
        new Keyframe(0f, 1f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f));

    public void Play(float damage, Camera camera)
    {
        // 重新借出时，从动画第一帧恢复位置、缩放和透明度。
        SetUseUnscaledTime(false, true);
        ResetPosition();
        SetProperties(
            damage.ToString("0.##"), lifetime, Vector3.up, true,
            MMFloatingTextSpawner.AlignmentModes.Fixed, Vector3.up, true, camera,
            false, null, 0f, 0f,           // X
            true, rise, 0f, riseHeight,    // Y
            false, null, 0f, 0f,           // Z
            true, opacity, 0f, 1f,
            true, scale, 0f, 1f,
            false, null);
    }

    public override void SetText(string value)
    {
        base.SetText(value);
        if (shadow != null) shadow.text = value;
    }

    public override void SetOpacity(float opacity)
    {
        base.SetOpacity(opacity);
        if (shadow == null) return;
        Color color = shadow.color;
        color.a = 0.8f * opacity;
        shadow.color = color;
    }

    protected override void TurnOff()
    {
        if (PoolManager.Instance == null || !PoolManager.Instance.Release(gameObject))
            base.TurnOff();
    }
}
