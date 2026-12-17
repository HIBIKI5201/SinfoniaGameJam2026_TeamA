using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ゲーム中のポーズメニューを管理する。
/// LumenInputのPlayer/Pauseアクションで一時停止と再開を切り替え、
/// 「つづける」「BGM・効果音の音量設定」「タイトルに戻る」を操作できるようにする。
/// ステージのシーンに1つ置く。
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private InputActionReference _pauseAction;
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private VolumeSettingsController _volumeSettings;
    [SerializeField] private Button _titleButton;
    [SerializeField] private string _titleSceneName;
    [SerializeField] private MonoBehaviour[] _behavioursToDisableWhilePaused;

    private readonly List<MonoBehaviour> _disabledBehaviours = new List<MonoBehaviour>();
    private bool _isPaused;
    private bool _hasGameEnded;
    private bool _hasSelectedTitle;
    private bool _shouldDisablePauseAction;
    private bool _wasCursorVisible;
    private CursorLockMode _previousCursorLockMode;

    /// <summary>現在ポーズ中かどうか。</summary>
    public bool IsPaused => _isPaused;

    private void Awake()
    {
        if (_pauseAction == null || _pauseAction.action == null ||
            _pausePanel == null || _resumeButton == null || _volumeSettings == null ||
            _volumeSettings.BgmVolumeSlider == null ||
            _volumeSettings.SeVolumeSlider == null ||
            _titleButton == null || string.IsNullOrWhiteSpace(_titleSceneName))
        {
            Debug.LogError("PauseMenuControllerの参照またはタイトルシーン名がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        if (_pausePanel == gameObject || transform.IsChildOf(_pausePanel.transform))
        {
            // パネルを隠したときに自分自身まで止まると、再開操作を受け取れなくなる。
            Debug.LogError("PauseMenuControllerはPause Panelの外に置いてください。", this);
            enabled = false;
            return;
        }

        _resumeButton.onClick.AddListener(ResumeGame);
        _titleButton.onClick.AddListener(OnTitleButtonClicked);
        ConfigureNavigation();
        _pausePanel.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerDied += OnGameEnded;
        GameEvents.OnBossDefeated += OnGameEnded;

        if (_pauseAction != null && _pauseAction.action != null)
        {
            _pauseAction.action.performed += OnPauseActionPerformed;

            // PlayerInput側で有効化されていない場合だけ、ここで有効化する。
            if (!_pauseAction.action.enabled)
            {
                _pauseAction.action.Enable();
                _shouldDisablePauseAction = true;
            }
        }
    }

    private void Start()
    {
        // Startより先にポーズや終了が起きていた場合は、その状態を上書きしない。
        if (_isPaused || _hasGameEnded)
        {
            return;
        }

        Time.timeScale = 1f;
        _pausePanel.SetActive(false);
    }

    private void Update()
    {
        // 背景をクリックするなどして選択が外れたら、「つづける」へ戻す。
        if (_isPaused && EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == null)
        {
            _resumeButton.Select();
        }
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerDied -= OnGameEnded;
        GameEvents.OnBossDefeated -= OnGameEnded;

        if (_pauseAction != null && _pauseAction.action != null)
        {
            _pauseAction.action.performed -= OnPauseActionPerformed;

            if (_shouldDisablePauseAction)
            {
                _pauseAction.action.Disable();
                _shouldDisablePauseAction = false;
            }
        }
    }

    private void OnDestroy()
    {
        if (_resumeButton != null)
        {
            _resumeButton.onClick.RemoveListener(ResumeGame);
        }

        if (_titleButton != null)
        {
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
        }

        // シーン遷移以外で破棄されても、ゲームが止まったままにならないようにする。
        if (_isPaused && !_hasGameEnded && !_hasSelectedTitle)
        {
            RestoreBehaviours();
            RestoreCursor();
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// ポーズ中なら再開し、プレイ中なら一時停止する。
    /// LumenInputのPlayer/Pauseアクションから呼ばれる。
    /// </summary>
    public void TogglePause()
    {
        if (_isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    /// <summary>
    /// ゲームを一時停止し、ポーズメニューを表示する。
    /// Time.timeScaleを0にするため、ボス戦タイムと連続キルの猶予も止まる。
    /// </summary>
    public void PauseGame()
    {
        if (_isPaused || _hasGameEnded || _hasSelectedTitle)
        {
            return;
        }

        _isPaused = true;
        _wasCursorVisible = Cursor.visible;
        _previousCursorLockMode = Cursor.lockState;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        DisableBehaviours();
        _pausePanel.SetActive(true);
        Time.timeScale = 0f;
        _resumeButton.Select();
    }

    /// <summary>
    /// ポーズメニューを閉じ、ゲームを再開する。
    /// </summary>
    public void ResumeGame()
    {
        if (!_isPaused || _hasGameEnded || _hasSelectedTitle)
        {
            return;
        }

        _isPaused = false;
        _pausePanel.SetActive(false);
        RestoreBehaviours();
        RestoreCursor();
        Time.timeScale = 1f;
    }

    private void OnPauseActionPerformed(InputAction.CallbackContext context)
    {
        if (_hasGameEnded || _hasSelectedTitle)
        {
            return;
        }

        TogglePause();
    }

    private void OnGameEnded()
    {
        _hasGameEnded = true;

        if (!_isPaused)
        {
            return;
        }

        // 終了後にEscで再開できないよう、メニューだけを閉じる。
        // 時間と無効化したBehaviourは、GameFlowControllerの終了処理に任せる。
        _isPaused = false;
        _pausePanel.SetActive(false);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void OnTitleButtonClicked()
    {
        if (_hasSelectedTitle)
        {
            return;
        }

        _hasSelectedTitle = true;
        _isPaused = false;
        _pausePanel.SetActive(false);
        _resumeButton.interactable = false;
        _volumeSettings.SetInteractable(false);
        _titleButton.interactable = false;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale = 1f;
        SceneManager.LoadScene(_titleSceneName);
    }

    private void DisableBehaviours()
    {
        _disabledBehaviours.Clear();

        if (_behavioursToDisableWhilePaused == null)
        {
            return;
        }

        foreach (MonoBehaviour behaviour in _behavioursToDisableWhilePaused)
        {
            // もともと無効だったものは、再開時に勝手に有効化しない。
            if (behaviour != null && behaviour != this && behaviour.enabled)
            {
                _disabledBehaviours.Add(behaviour);
                behaviour.enabled = false;
            }
        }
    }

    private void RestoreBehaviours()
    {
        foreach (MonoBehaviour behaviour in _disabledBehaviours)
        {
            if (behaviour != null)
            {
                behaviour.enabled = true;
            }
        }

        _disabledBehaviours.Clear();
    }

    private void RestoreCursor()
    {
        Cursor.visible = _wasCursorVisible;
        Cursor.lockState = _previousCursorLockMode;
    }

    private void ConfigureNavigation()
    {
        SetNavigation(_resumeButton, _titleButton, _volumeSettings.BgmVolumeSlider);
        SetNavigation(
            _volumeSettings.BgmVolumeSlider,
            _resumeButton,
            _volumeSettings.SeVolumeSlider);
        SetNavigation(
            _volumeSettings.SeVolumeSlider,
            _volumeSettings.BgmVolumeSlider,
            _titleButton);
        SetNavigation(_titleButton, _volumeSettings.SeVolumeSlider, _resumeButton);
    }

    private void SetNavigation(Selectable selectable, Selectable previous, Selectable next)
    {
        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnLeft = previous;
        navigation.selectOnRight = next;
        navigation.selectOnUp = previous;
        navigation.selectOnDown = next;
        selectable.navigation = navigation;
    }
}
