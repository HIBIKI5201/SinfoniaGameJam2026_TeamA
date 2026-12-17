using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// タイトル画面のボタン操作と、設定パネルの開閉を管理する。
/// 「はじめる」を押すと、Inspectorで指定したステージ選択シーンへ遷移する。
/// </summary>
public class TitleScreenController : MonoBehaviour
{
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private GameObject _settingsPanel;

    // 設定項目がまだない場合は空欄でよい。そのときは「とじる」ボタンが最初に選ばれる。
    // 音量スライダーなどを追加したら、一番上の項目をここに入れる。
    [SerializeField] private Selectable _settingsFirstSelectable;
    [SerializeField] private Button _settingsCloseButton;
    [SerializeField] private string _stageSelectSceneName;

    private bool _hasStartRequested;
    private bool _isSettingsOpen;

    private void Awake()
    {
        if (_startButton == null || _settingsButton == null || _quitButton == null ||
            _settingsPanel == null || _settingsCloseButton == null ||
            string.IsNullOrWhiteSpace(_stageSelectSceneName))
        {
            Debug.LogError("TitleScreenControllerの参照または遷移先シーン名がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        _startButton.onClick.AddListener(OnStartButtonClicked);
        _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
        _quitButton.onClick.AddListener(OnQuitButtonClicked);
        _settingsCloseButton.onClick.AddListener(OnSettingsCloseButtonClicked);

        ConfigureButtonNavigation();
        _settingsPanel.SetActive(false);
    }

    private void Start()
    {
        // マウスを使わなくても、最初から「はじめる」が選ばれた状態にする。
        _startButton.Select();
    }

    private void Update()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        // 背景をクリックするなどして選択が外れたら、操作できる場所へ戻す。
        if (EventSystem.current.currentSelectedGameObject == null)
        {
            Selectable selectable = _isSettingsOpen
                ? GetSettingsFirstSelectable()
                : _startButton;
            selectable.Select();
        }
    }

    private void OnDestroy()
    {
        if (_startButton != null)
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
        }

        if (_settingsButton != null)
        {
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
        }

        if (_quitButton != null)
        {
            _quitButton.onClick.RemoveListener(OnQuitButtonClicked);
        }

        if (_settingsCloseButton != null)
        {
            _settingsCloseButton.onClick.RemoveListener(OnSettingsCloseButtonClicked);
        }
    }

    private void OnStartButtonClicked()
    {
        if (_hasStartRequested)
        {
            return;
        }

        _hasStartRequested = true;
        SetMainButtonsInteractable(false);
        SceneManager.LoadScene(_stageSelectSceneName);
    }

    private void OnSettingsButtonClicked()
    {
        _isSettingsOpen = true;
        _settingsPanel.SetActive(true);

        // 設定を開いている間は、後ろのタイトルボタンを選べないようにする。
        SetMainButtonsInteractable(false);
        GetSettingsFirstSelectable().Select();
    }

    private void OnSettingsCloseButtonClicked()
    {
        _isSettingsOpen = false;
        _settingsPanel.SetActive(false);
        SetMainButtonsInteractable(true);

        // 閉じた後は、開く前に選んでいた「設定」へ戻す。
        _settingsButton.Select();
    }

    private void OnQuitButtonClicked()
    {
        Application.Quit();
    }

    private Selectable GetSettingsFirstSelectable()
    {
        // 最初に選ぶUIが指定されていなければ、「とじる」ボタンを選ぶ。
        return _settingsFirstSelectable != null
            ? _settingsFirstSelectable
            : _settingsCloseButton;
    }

    private void ConfigureButtonNavigation()
    {
        // 上下キーやゲームパッドで、3つのボタンを循環して選べるようにする。
        SetVerticalNavigation(_startButton, _quitButton, _settingsButton);
        SetVerticalNavigation(_settingsButton, _startButton, _quitButton);
        SetVerticalNavigation(_quitButton, _settingsButton, _startButton);
    }

    private void SetVerticalNavigation(Button button, Selectable up, Selectable down)
    {
        Navigation navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down
        };
        button.navigation = navigation;
    }

    private void SetMainButtonsInteractable(bool isInteractable)
    {
        _startButton.interactable = isInteractable;
        _settingsButton.interactable = isInteractable;
        _quitButton.interactable = isInteractable;
    }
}
