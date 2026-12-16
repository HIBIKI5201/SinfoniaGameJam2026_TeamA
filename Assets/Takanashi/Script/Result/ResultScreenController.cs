using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// リザルト画面に、クリア／ゲームオーバーと結果の内訳を表示する。
/// 表示する値はGameResultDataから受け取り、
/// 「もう一度」「ステージ選択」「タイトル」のボタンでシーンを移る。
/// </summary>
public class ResultScreenController : MonoBehaviour
{
    [SerializeField] private TMP_Text _resultTitleText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _defeatedCountText;
    [SerializeField] private TMP_Text _stealthKillCountText;
    [SerializeField] private TMP_Text _highestComboMultiplierText;
    [SerializeField] private TMP_Text _bossTimeText;
    [SerializeField] private TMP_Text _bossTimeBonusText;
    [SerializeField] private TMP_Text _highScoreText;
    [SerializeField] private TMP_Text _newRecordText;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _stageSelectButton;
    [SerializeField] private Button _titleButton;
    [SerializeField] private string _stageSelectSceneName;
    [SerializeField] private string _titleSceneName;

    private bool _hasSelectedDestination;

    private void Awake()
    {
        if (_resultTitleText == null || _scoreText == null ||
            _retryButton == null || _stageSelectButton == null || _titleButton == null ||
            string.IsNullOrWhiteSpace(_stageSelectSceneName) ||
            string.IsNullOrWhiteSpace(_titleSceneName))
        {
            Debug.LogError("ResultScreenControllerの表示先・ボタン・シーン名がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        if (_defeatedCountText == null || _stealthKillCountText == null ||
            _highestComboMultiplierText == null || _bossTimeText == null ||
            _newRecordText == null)
        {
            // データ自体は渡るが、表示先がなければ内訳やNEW RECORDは見えない。
            Debug.LogWarning("リザルトの内訳またはNEW RECORDの表示先がInspectorで設定されていません。", this);
        }

        _retryButton.onClick.AddListener(OnRetryButtonClicked);
        _stageSelectButton.onClick.AddListener(OnStageSelectButtonClicked);
        _titleButton.onClick.AddListener(OnTitleButtonClicked);
    }

    private void Start()
    {
        bool canRetry = false;

        if (GameResultData.HasResult)
        {
            _resultTitleText.text = GameResultData.IsClear ? "CLEAR" : "GAME OVER";
            _scoreText.text = GameResultData.Score.ToString();
            
            SetText(_defeatedCountText, GameResultData.DefeatedCount.ToString());
            SetText(_stealthKillCountText, GameResultData.StealthKillCount.ToString());
            SetText(
                _highestComboMultiplierText,
                FormatMultiplier(GameResultData.HighestComboMultiplier));
            SetText(
                _bossTimeText,
                GameResultData.HasBossTime
                    ? FormatTime(GameResultData.BossElapsedSeconds)
                    : "--:--.--");
            SetText(_bossTimeBonusText, $"+{GameResultData.BossTimeBonus}");
            SetText(_highScoreText, GameResultData.HighScore.ToString());
            RefreshNewRecord(GameResultData.IsNewRecord);

            canRetry = !string.IsNullOrWhiteSpace(GameResultData.StageSceneName);
        }
        else
        {
            // リザルト画面だけを直接再生したときの確認用表示。
            Debug.LogWarning("GameResultDataに結果が入っていません。", this);
            _resultTitleText.text = "RESULT";
            _scoreText.text = "0";
            
            SetText(_defeatedCountText, "0");
            SetText(_stealthKillCountText, "0");
            SetText(_highestComboMultiplierText, FormatMultiplier(1f));
            SetText(_bossTimeText, "--:--.--");
            SetText(_bossTimeBonusText, "+0");
            SetText(_highScoreText, "0");
            RefreshNewRecord(false);
        }

        _retryButton.interactable = canRetry;
        SetupButtonNavigation(canRetry);

        // マウスなしでも選べるよう、最初からボタンを選択しておく。
        if (canRetry)
        {
            _retryButton.Select();
        }
        else
        {
            _stageSelectButton.Select();
        }
    }

    private void OnDestroy()
    {
        if (_retryButton != null)
        {
            _retryButton.onClick.RemoveListener(OnRetryButtonClicked);
        }

        if (_stageSelectButton != null)
        {
            _stageSelectButton.onClick.RemoveListener(OnStageSelectButtonClicked);
        }

        if (_titleButton != null)
        {
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
        }
    }

    private void OnRetryButtonClicked()
    {
        LoadScene(GameResultData.StageSceneName);
    }

    private void OnStageSelectButtonClicked()
    {
        LoadScene(_stageSelectSceneName);
    }

    private void OnTitleButtonClicked()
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
        _retryButton.interactable = false;
        _stageSelectButton.interactable = false;
        _titleButton.interactable = false;

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void SetupButtonNavigation(bool canRetry)
    {
        if (canRetry)
        {
            SetButtonNavigation(_retryButton, _titleButton, _stageSelectButton);
            SetButtonNavigation(_stageSelectButton, _retryButton, _titleButton);
            SetButtonNavigation(_titleButton, _stageSelectButton, _retryButton);
        }
        else
        {
            SetButtonNavigation(_stageSelectButton, _titleButton, _titleButton);
            SetButtonNavigation(_titleButton, _stageSelectButton, _stageSelectButton);
        }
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

    private void RefreshNewRecord(bool isNewRecord)
    {
        if (_newRecordText == null)
        {
            return;
        }

        _newRecordText.text = "NEW RECORD";
        _newRecordText.gameObject.SetActive(isNewRecord);
    }

    private void SetText(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private string FormatMultiplier(float multiplier)
    {
        return $"×{multiplier:0.##}";
    }

    private string FormatTime(float elapsedSeconds)
    {
        // 先に百分の一秒へ丸めることで、59.999秒が「00:60.00」にならないようにする。
        int totalHundredths = Mathf.RoundToInt(Mathf.Max(0f, elapsedSeconds) * 100f);
        int minutes = totalHundredths / 6000;
        int seconds = totalHundredths % 6000 / 100;
        int hundredths = totalHundredths % 100;
        return $"{minutes:00}:{seconds:00}.{hundredths:00}";
    }
}
