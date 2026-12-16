using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// リザルト画面に、クリア／ゲームオーバー・スコア・タイムを表示する。
/// 表示する値はGameResultDataから受け取る。
/// </summary>
public class ResultScreenController : MonoBehaviour
{
    [SerializeField] private TMP_Text _resultTitleText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private Button _returnButton;
    [SerializeField] private string _returnSceneName;

    private void Awake()
    {
        if (_resultTitleText == null || _scoreText == null || _timeText == null)
        {
            Debug.LogError("ResultScreenControllerの表示先がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        if (_returnButton != null)
        {
            if (string.IsNullOrWhiteSpace(_returnSceneName))
            {
                Debug.LogError("戻り先のシーン名がInspectorで設定されていません。", this);
                enabled = false;
                return;
            }

            _returnButton.onClick.AddListener(OnReturnButtonClicked);
        }
    }

    private void Start()
    {
        if (GameResultData.HasResult)
        {
            _resultTitleText.text = GameResultData.IsClear ? "CLEAR" : "GAME OVER";
            _scoreText.text = GameResultData.Score.ToString();
            _timeText.text = FormatTime(GameResultData.ElapsedSeconds);
        }
        else
        {
            // リザルト画面だけを直接再生したときの確認用表示。
            Debug.LogWarning("GameResultDataに結果が入っていません。", this);
            _resultTitleText.text = "RESULT";
            _scoreText.text = "0";
            _timeText.text = FormatTime(0f);
        }

        if (_returnButton != null)
        {
            // マウスなしでも戻れるよう、最初からボタンを選択しておく。
            _returnButton.Select();
        }
    }

    private void OnDestroy()
    {
        if (_returnButton != null)
        {
            _returnButton.onClick.RemoveListener(OnReturnButtonClicked);
        }
    }

    private void OnReturnButtonClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(_returnSceneName);
    }

    private string FormatTime(float elapsedSeconds)
    {
        int minutes = Mathf.FloorToInt(elapsedSeconds / 60f);
        float seconds = elapsedSeconds - minutes * 60f;
        return $"{minutes:00}:{seconds:00.00}";
    }
}
