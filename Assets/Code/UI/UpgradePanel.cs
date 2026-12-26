using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UpgradePanel : MonoBehaviour
{
    [Serializable]
    class Card
    {
        public Button button;
        public Image accent;
        public Text title;
        public Text value;
        public Text description;
        public Text selectLabel;

        Graphic[] graphics;
        Color[] originalColors;

        public void CacheColors()
        {
            graphics = button.GetComponentsInChildren<Graphic>(true);
            originalColors = new Color[graphics.Length];
            for (int i = 0; i < graphics.Length; i++)
                originalColors[i] = graphics[i].color;

            var colors = button.colors;
            float gray = colors.disabledColor.grayscale;
            colors.disabledColor = new Color(gray, gray, gray, colors.disabledColor.a);
            button.colors = colors;
        }

        public void SetGray(bool grayOut)
        {
            for (int i = 0; i < graphics.Length; i++)
            {
                var graphic = graphics[i];
                // 背景由 Button 的 Disabled Color 控制。
                if (graphic == button.targetGraphic) continue;
                if (!grayOut)
                {
                    graphic.color = originalColors[i];
                    continue;
                }

                Color color = graphic.color;
                float gray = color.grayscale * 0.7f;
                if (graphic is Text) gray = Mathf.Max(0.52f, gray);
                graphic.color = new Color(gray, gray, gray, color.a);
            }
        }
    }

    [SerializeField] CanvasGroup panel;
    [SerializeField] Text nextWaveText;
    [SerializeField] Card[] cards;

    Action<UpgradeData> onChosen;
    UpgradeData[] choices;
    bool[] picked;
    int requiredPicks;
    int pickCount;
    int nextWave;
    Font font;

    void Awake()
    {
        panel.gameObject.SetActive(false);
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans SC", "SimHei" }, 32);
        if (font != null)
        {
            foreach (var label in panel.GetComponentsInChildren<Text>(true))
                label.font = font;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].CacheColors();
            cards[i].button.onClick.AddListener(() => Choose(index));
        }
    }

    public void Show(UpgradeData[] options, int nextWave, int requiredPicks, Action<UpgradeData> onSelected)
    {
        choices = options;
        onChosen = onSelected;
        this.nextWave = nextWave;
        this.requiredPicks = requiredPicks;
        pickCount = 0;
        picked = new bool[options.Length];
        RefreshPickCount();

        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            var upgrade = options[i];
            card.SetGray(false);
            card.button.interactable = true;
            card.selectLabel.text = "选择";
            card.title.text = upgrade.Title;
            card.description.text = upgrade.Description;
            bool isHealing = upgrade.Type == UpgradeData.Effect.Heal || upgrade.Type == UpgradeData.Effect.HealOnKill;
            card.value.text = isHealing
                ? $"+{upgrade.Amount:0.#}"
                : $"+{upgrade.Amount * 100f:0.#}%";
            card.value.color = upgrade.Accent;
            card.accent.color = upgrade.Accent;
        }

        panel.gameObject.SetActive(true);
        panel.interactable = true;
        if (EventSystem.current != null) cards[0].button.Select();
    }

    public void Hide()
    {
        onChosen = null;
        choices = null;
        picked = null;
        if (panel != null) panel.gameObject.SetActive(false);
    }

    void Choose(int index)
    {
        if (onChosen == null || !panel.interactable || picked[index]) return;
        picked[index] = true;
        pickCount++;
        cards[index].button.interactable = false;
        cards[index].selectLabel.text = "已选";
        cards[index].SetGray(true);
        RefreshPickCount();
        panel.interactable = pickCount < requiredPicks;
        if (panel.interactable && EventSystem.current != null)
        {
            foreach (var card in cards)
            {
                if (card.button.interactable)
                {
                    card.button.Select();
                    break;
                }
            }
        }
        onChosen.Invoke(choices[index]);
    }

    void RefreshPickCount()
    {
        nextWaveText.text = $"已选 {pickCount} / {requiredPicks}　选满后开始第 {nextWave} 波";
    }

    void OnDestroy()
    {
        if (font != null) Destroy(font);
    }
}
