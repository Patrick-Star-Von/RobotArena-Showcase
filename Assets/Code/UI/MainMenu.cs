using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] Button startButton;
    [SerializeField] Button quitButton;

    Font menuFont;

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 与战斗界面一样，使用系统中文字体显示按钮文字。
        menuFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans SC", "SimHei" }, 32);

        if (menuFont != null)
        {
            startButton.GetComponentInChildren<Text>().font = menuFont;
            quitButton.GetComponentInChildren<Text>().font = menuFont;
        }

        startButton.onClick.AddListener(StartGame);
        quitButton.onClick.AddListener(QuitGame);
    }

    public void StartGame()
    {
        startButton.interactable = false;
        quitButton.interactable = false;
        SceneManager.LoadScene("Battle");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        if (menuFont != null) Destroy(menuFont);
    }
}
