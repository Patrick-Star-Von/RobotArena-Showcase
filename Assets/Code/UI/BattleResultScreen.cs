using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultScreen : MonoBehaviour
{
    public event System.Action OnShowing;

    [SerializeField] BattleManager battle;
    [SerializeField] Health playerHealth;
    [SerializeField] CanvasGroup panel;
    [SerializeField] Text title;
    [SerializeField] GameObject defeatIcon;
    [SerializeField] GameObject victoryIcon;
    [SerializeField] Button restartButton;
    [SerializeField] Button quitButton;

    Font menuFont;
    float previousTimeScale;
    bool paused;
    bool showing;

    void Awake()
    {
        panel.gameObject.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        quitButton.onClick.AddListener(Quit);
    }

    void OnEnable()
    {
        battle.OnVictory += ShowVictory;
        playerHealth.OnDeath += ShowDefeat;
    }

    void OnDisable()
    {
        battle.OnVictory -= ShowVictory;
        playerHealth.OnDeath -= ShowDefeat;
        ResumeTime();
    }

    void OnDestroy()
    {
        if (menuFont != null) Destroy(menuFont);
    }

    void ShowVictory() => Show(true);
    void ShowDefeat() => Show(false);

    void Show(bool victory)
    {
        if (showing) return;
        showing = true;
        OnShowing?.Invoke();
        title.text = victory ? "胜利" : "已死亡";
        victoryIcon.SetActive(victory);
        defeatIcon.SetActive(!victory);
        previousTimeScale = Time.timeScale;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Unity 内置的西文字体缺少中文字符，使用 Windows 上的中文字体。
        menuFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans SC", "SimHei" }, 32);
        foreach (var label in panel.GetComponentsInChildren<Text>(true))
            label.font = menuFont;

        StartCoroutine(Reveal(victory));
    }

    IEnumerator Reveal(bool victory)
    {
        panel.alpha = 0f;
        panel.interactable = false;
        panel.gameObject.SetActive(true);
        // 胜利事件会在最后一只敌人回收后触发，玩家死亡动画使用非缩放时间。
        paused = true;
        Time.timeScale = 0f;
        if (!victory) yield return new WaitForSecondsRealtime(0.6f);
        while (panel.alpha < 1f)
        {
            panel.alpha = Mathf.MoveTowards(panel.alpha, 1f, Time.unscaledDeltaTime * 4f);
            yield return null;
        }
        panel.interactable = true;
        restartButton.Select();
    }

    void ResumeTime()
    {
        if (!paused) return;
        Time.timeScale = previousTimeScale;
        paused = false;
    }

    void Restart()
    {
        panel.interactable = false;
        ResumeTime();
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
