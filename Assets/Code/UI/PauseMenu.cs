using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Serializable]
    class BindingRow
    {
        public string label;
        public string actionName;
        public int bindingIndex;
        public Button button;
        public Text value;
    }

    [SerializeField] InputManager input;
    [SerializeField] BattleResultScreen result;
    [SerializeField] CanvasGroup panel;
    [SerializeField] GameObject homePage;
    [SerializeField] GameObject settingsPage;
    [SerializeField] GameObject bindingsPage;
    [SerializeField] GameObject audioPage;
    [SerializeField] AudioVolumeSettings audioSettings;
    [SerializeField] RunUpgradePage runUpgradesPage;
    [SerializeField] Button settingsButton;
    [SerializeField] Button quitButton;
    [SerializeField] Button bindingsButton;
    [SerializeField] Button audioButton;
    [SerializeField] Button runUpgradesButton;
    [SerializeField] Button settingsBackButton;
    [SerializeField] Button bindingsBackButton;
    [SerializeField] Button audioBackButton;
    [SerializeField] Button runUpgradesBackButton;
    [SerializeField] BindingRow[] rows;
    [SerializeField] Text status;
    [SerializeField] Button resumeButton;
    [SerializeField] Button resetButton;

    enum Page { Home, Settings, Bindings, RunUpgrades, Audio }

    Page currentPage;
    Font menuFont;
    float previousTimeScale;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    bool open;
    bool resumeRequested;
    int rebindFinishedFrame = -1;

    void Awake()
    {
        panel.gameObject.SetActive(false);
        resumeButton.onClick.AddListener(RequestResume);
        settingsButton.onClick.AddListener(() => ShowPage(Page.Settings));
        quitButton.onClick.AddListener(Quit);
        bindingsButton.onClick.AddListener(() => ShowPage(Page.Bindings));
        audioButton.onClick.AddListener(() => ShowPage(Page.Audio));
        runUpgradesButton.onClick.AddListener(() => ShowPage(Page.RunUpgrades));
        settingsBackButton.onClick.AddListener(GoBack);
        bindingsBackButton.onClick.AddListener(GoBack);
        audioBackButton.onClick.AddListener(GoBack);
        runUpgradesBackButton.onClick.AddListener(GoBack);
        resetButton.onClick.AddListener(ResetBindings);
        foreach (var row in rows)
            row.button.onClick.AddListener(() => BeginRebind(row));
    }

    void OnEnable()
    {
        result.OnShowing += Close;
    }

    void OnDisable()
    {
        result.OnShowing -= Close;
        Close();
    }

    void OnDestroy()
    {
        if (menuFont != null) Destroy(menuFont);
    }

    void Update()
    {
        // 录入结束的那一帧，Esc 只用于取消改键。
        if (!input.isActiveAndEnabled || input.IsRebinding ||
            rebindFinishedFrame == Time.frameCount || !input.PausePressed)
            return;

        if (open) GoBack();
        else if (Time.timeScale > 0f) Open();
    }

    void LateUpdate()
    {
        // 等玩家本帧的 Update 结束，避免点击继续游戏的左键触发攻击。
        if (resumeRequested) Close();
    }

    void Open()
    {
        if (menuFont == null)
        {
            menuFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans SC", "SimHei" }, 32);
            foreach (var label in panel.GetComponentsInChildren<Text>(true))
                label.font = menuFont;
        }

        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        open = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panel.gameObject.SetActive(true);
        ShowPage(Page.Home);
    }

    void ShowPage(Page page)
    {
        if (currentPage == Page.Audio && page != Page.Audio)
            audioSettings.Save();
        currentPage = page;
        homePage.SetActive(page == Page.Home);
        settingsPage.SetActive(page == Page.Settings);
        bindingsPage.SetActive(page == Page.Bindings);
        audioPage.SetActive(page == Page.Audio);
        runUpgradesPage.gameObject.SetActive(page == Page.RunUpgrades);

        if (page == Page.Bindings)
        {
            status.text = string.Empty;
            RefreshBindings();
        }
    }

    void GoBack()
    {
        switch (currentPage)
        {
            case Page.Bindings:
            case Page.Audio:
                ShowPage(Page.Settings);
                break;
            case Page.Settings:
            case Page.RunUpgrades:
                ShowPage(Page.Home);
                break;
            case Page.Home:
                RequestResume();
                break;
        }
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void RequestResume()
    {
        resumeRequested = open;
    }

    void Close()
    {
        if (!open) return;
        audioSettings.Save();
        open = false;
        resumeRequested = false;
        input.CancelRebind();
        panel.gameObject.SetActive(false);
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    void BeginRebind(BindingRow row)
    {
        if (!input.StartRebind(row.actionName, row.bindingIndex, applied => FinishRebind(row, applied)))
            return;

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        panel.interactable = false;
        row.value.text = "等待输入";
        status.text = $"请按下「{row.label}」的新按键　Esc 取消";
    }

    void FinishRebind(BindingRow row, bool applied)
    {
        rebindFinishedFrame = Time.frameCount;
        panel.interactable = true;
        if (!open) return;

        RefreshBindings();
        status.text = applied ? $"{row.label}已更新" : "已取消改键";
    }

    void ResetBindings()
    {
        input.ResetBindings();
        RefreshBindings();
        status.text = "已恢复默认按键";
    }

    void RefreshBindings()
    {
        foreach (var row in rows)
        {
            string key = input.GetBindingDisplayString(row.actionName, row.bindingIndex);
            row.value.text = key switch
            {
                "LMB" => "鼠标左键",
                "RMB" => "鼠标右键",
                "MMB" => "鼠标中键",
                _ => key
            };
        }
    }
}
