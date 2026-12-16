using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ステージ選択画面のボタン操作を管理する。
/// Inspectorに登録したステージのボタンから各ステージへ遷移し、
/// ハイスコア表示先が指定されていれば、そのステージの記録も表示する。
/// </summary>
public class StageSelectController : MonoBehaviour
{
    [SerializeField] private StageSelectEntry[] _stageEntries;
    [SerializeField] private Button _backButton;
    [SerializeField] private string _titleSceneName;

    private UnityAction[] _stageButtonActions;
    private bool _hasSelectedDestination;

    private void Awake()
    {
        if (_stageEntries == null || _stageEntries.Length == 0 ||
            _backButton == null || string.IsNullOrWhiteSpace(_titleSceneName))
        {
            Debug.LogError("StageSelectControllerのステージ・戻るボタン・タイトルシーン名がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        HashSet<Button> usedButtons = new HashSet<Button>();

        foreach (StageSelectEntry entry in _stageEntries)
        {
            if (entry == null || entry.Button == null ||
                string.IsNullOrWhiteSpace(entry.SceneName) ||
                !usedButtons.Add(entry.Button))
            {
                Debug.LogError("StageSelectControllerのステージ設定が不足しているか、同じボタンが重複しています。", this);
                enabled = false;
                return;
            }
        }

        if (usedButtons.Contains(_backButton))
        {
            Debug.LogError("StageSelectControllerの戻るボタンがステージのボタンと重複しています。", this);
            enabled = false;
            return;
        }

        _stageButtonActions = new UnityAction[_stageEntries.Length];

        for (int i = 0; i < _stageEntries.Length; i++)
        {
            StageSelectEntry entry = _stageEntries[i];
            RefreshHighScore(entry);

            // ループ変数をそのまま使うと最後のステージを指してしまうため、
            // ボタンごとに番号をコピーして登録する。
            int entryIndex = i;
            _stageButtonActions[i] = () => OnStageButtonClicked(entryIndex);
            entry.Button.onClick.AddListener(_stageButtonActions[i]);
        }

        _backButton.onClick.AddListener(OnBackButtonClicked);
        ConfigureButtonNavigation();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        // マウスを使わなくても、最初から1つ目のステージが選ばれた状態にする。
        _stageEntries[0].Button.Select();
    }

    private void Update()
    {
        if (_hasSelectedDestination || EventSystem.current == null)
        {
            return;
        }

        // 背景をクリックするなどして選択が外れたら、1つ目のステージへ戻す。
        if (EventSystem.current.currentSelectedGameObject == null)
        {
            _stageEntries[0].Button.Select();
        }
    }

    private void OnDestroy()
    {
        if (_stageEntries != null && _stageButtonActions != null)
        {
            int count = Mathf.Min(_stageEntries.Length, _stageButtonActions.Length);

            for (int i = 0; i < count; i++)
            {
                if (_stageEntries[i]?.Button != null && _stageButtonActions[i] != null)
                {
                    _stageEntries[i].Button.onClick.RemoveListener(_stageButtonActions[i]);
                }
            }
        }

        if (_backButton != null)
        {
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }
    }

    private void OnStageButtonClicked(int entryIndex)
    {
        LoadScene(_stageEntries[entryIndex].SceneName);
    }

    private void OnBackButtonClicked()
    {
        LoadScene(_titleSceneName);
    }

    private void LoadScene(string sceneName)
    {
        // ボタンの連打で、複数のシーンを読み込まないようにする。
        if (_hasSelectedDestination || string.IsNullOrWhiteSpace(sceneName))
        {
            return;
        }

        _hasSelectedDestination = true;
        SetAllButtonsInteractable(false);

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void RefreshHighScore(StageSelectEntry entry)
    {
        if (entry.HighScoreText == null)
        {
            return;
        }

        // GameFlowControllerが保存するときと同じキーで読み取る。
        string highScoreKey = $"LUMEN.HighScore.{entry.SceneName}";
        int highScore = PlayerPrefs.GetInt(highScoreKey, 0);
        entry.HighScoreText.text = $"BEST {highScore}";
    }

    private void ConfigureButtonNavigation()
    {
        // ステージのボタンと戻るボタンを、方向キーで循環して選べるようにする。
        int buttonCount = _stageEntries.Length + 1;

        for (int i = 0; i < buttonCount; i++)
        {
            Button button = GetButtonAt(i);
            Button previousButton = GetButtonAt((i - 1 + buttonCount) % buttonCount);
            Button nextButton = GetButtonAt((i + 1) % buttonCount);
            SetButtonNavigation(button, previousButton, nextButton);
        }
    }

    private Button GetButtonAt(int index)
    {
        return index < _stageEntries.Length
            ? _stageEntries[index].Button
            : _backButton;
    }

    private void SetButtonNavigation(Button button, Button previousButton, Button nextButton)
    {
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnLeft = previousButton;
        navigation.selectOnRight = nextButton;
        navigation.selectOnUp = previousButton;
        navigation.selectOnDown = nextButton;
        button.navigation = navigation;
    }

    private void SetAllButtonsInteractable(bool isInteractable)
    {
        foreach (StageSelectEntry entry in _stageEntries)
        {
            entry.Button.interactable = isInteractable;
        }

        _backButton.interactable = isInteractable;
    }
}
