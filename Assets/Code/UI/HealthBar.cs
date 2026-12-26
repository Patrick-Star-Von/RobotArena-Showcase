using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class HealthBar : MonoBehaviour
{
    [SerializeField] Health health;
    [SerializeField] RectTransform fill;
    [SerializeField] Text valueText;
    [SerializeField] bool hideOnDeath;

    Canvas barCanvas;

    void Awake()
    {
        barCanvas = GetComponent<Canvas>();
    }

    void OnEnable()
    {
        health.OnHealthChanged += Refresh;
        Refresh(health.currentHealth, health.MaxHealth);
    }

    void OnDisable()
    {
        health.OnHealthChanged -= Refresh;
    }

    void Refresh(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        // 填充条左端固定，右端锚点按父容器宽度的比例移动。
        fill.anchorMax = new Vector2(ratio, 1f);

        if (valueText != null)
            valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";

        if (hideOnDeath)
            barCanvas.enabled = current > 0f;
    }
}
