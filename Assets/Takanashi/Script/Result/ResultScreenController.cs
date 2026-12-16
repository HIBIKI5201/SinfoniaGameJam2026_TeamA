using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// リザルト画面に、クリア／ゲームオーバー・スコア・タイム・
/// ボス戦タイム・タイムボーナスを表示する。
/// 表示する値はGameResultDataから受け取る。
/// </summary>
public class ResultScreenController : MonoBehaviour
{
    [SerializeField] private TMP_Text _resultTitleText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _bossTimeText;
    [SerializeField] private TMP_Text _bossTimeBonusText;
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

        if (_bossTimeText == null || _bossTimeBonusText == null)
        {
            // データ自体は渡るが、表示先がなければリザルト画面では見えない。
            Debug.LogWarning("ボス戦タイムまたはタイムボーナスの表示先がInspectorで設定されていません。", this);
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

            if (_bossTimeText != null)
            {
                _bossTimeText.text = GameResultData.HasBossTime
                    ? FormatTime(GameResultData.BossElapsedSeconds)
                    : "--:--.--";
            }

            if (_bossTimeBonusText != null)
            {
                _bossTimeBonusText.text = $"+{GameResultData.BossTimeBonus}";
            }
        }
        else
        {
            // リザルト画面だけを直接再生したときの確認用表示。
            Debug.LogWarning("GameResultDataに結果が入っていません。", this);
            _resultTitleText.text = "RESULT";
            _scoreText.text = "0";
            _timeText.text = FormatTime(0f);

            if (_bossTimeText != null)
            {
                _bossTimeText.text = "--:--.--";
            }

            if (_bossTimeBonusText != null)
            {
                _bossTimeBonusText.text = "+0";
            }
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
        // 先に百分の一秒へ丸めることで、59.999秒が「00:60.00」にならないようにする。
        int totalHundredths = Mathf.RoundToInt(Mathf.Max(0f, elapsedSeconds) * 100f);
        int minutes = totalHundredths / 6000;
        int seconds = totalHundredths % 6000 / 100;
        int hundredths = totalHundredths % 100;
        return $"{minutes:00}:{seconds:00}.{hundredths:00}";
    }
}
