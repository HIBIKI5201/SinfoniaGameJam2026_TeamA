using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ゲームの終わり方を決める。
/// 残機0のイベントでゲームオーバー、ボス撃破のイベントでクリアにし、
/// 内訳・合計スコア・ハイスコアを保存してからリザルト画面へ移る。
/// </summary>
public class GameFlowController : MonoBehaviour
{
    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private StageTimer _stageTimer;
    [SerializeField] private BossTimeScore _bossTimeScore;
    [SerializeField] private string _stageSceneName;
    [SerializeField] private string _resultSceneName;
    [SerializeField] private float _resultDelaySeconds = 1.5f;
    [SerializeField] private MonoBehaviour[] _behavioursToDisableOnEnd;

    private bool _hasEnded;

    private void Awake()
    {
        if (_scoreManager == null || _stageTimer == null || _bossTimeScore == null ||
            string.IsNullOrWhiteSpace(_resultSceneName))
        {
            Debug.LogError("GameFlowControllerの参照またはリザルトのシーン名がInspectorで設定されていません。", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerDied += OnPlayerDied;
        GameEvents.OnBossDefeated += OnBossDefeated;
    }

    private void Start()
    {
        // Startより先に終了イベントを受け取っていた場合は、その結果を消さない。
        if (_hasEnded)
        {
            return;
        }

        // 前のシーンで止めたままになっていても、ステージ開始時は通常速度へ戻す。
        Time.timeScale = 1f;
        GameResultData.Clear();
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerDied -= OnPlayerDied;
        GameEvents.OnBossDefeated -= OnBossDefeated;
    }

    private void OnPlayerDied()
    {
        EndGame(false);
    }

    private void OnBossDefeated()
    {
        EndGame(true);
    }

    private void EndGame(bool isClear)
    {
        // ゲームオーバーとクリアが同時に起きても、先に起きた方だけを採用する。
        if (_hasEnded)
        {
            return;
        }

        _hasEnded = true;

        float elapsedSeconds = _stageTimer.StopTimer();
        float bossElapsedSeconds = 0f;
        int bossTimeBonus = 0;
        bool hasBossTime = false;

        if (isClear)
        {
            // リザルトへ渡す前にボーナスを確定し、合計スコアへ加える。
            bossTimeBonus = _bossTimeScore.CompleteBossBattle();
            hasBossTime = _bossTimeScore.HasRecordedTime;
            bossElapsedSeconds = hasBossTime ? _bossTimeScore.ElapsedSeconds : 0f;

            if (bossTimeBonus > 0)
            {
                _scoreManager.AddScore(bossTimeBonus);
            }
        }

        int totalScore = _scoreManager.Score;

        // 倒した数には雑魚敵に加え、クリアした場合はボスも含める。
        int defeatedCount = _scoreManager.EnemyKillCount + (isClear ? 1 : 0);

        // Stage Scene Nameが空欄なら、現在遊んでいるシーンをもう一度読み込む。
        string stageSceneName = string.IsNullOrWhiteSpace(_stageSceneName)
            ? SceneManager.GetActiveScene().name
            : _stageSceneName;

        // ハイスコアはステージのシーンごとに保存する。
        // ゲームオーバーでも、合計スコアが上回れば更新する。
        string highScoreKey = $"LUMEN.HighScore.{stageSceneName}";
        int previousHighScore = PlayerPrefs.GetInt(highScoreKey, 0);
        bool isNewRecord = totalScore > previousHighScore;
        int highScore = Mathf.Max(previousHighScore, totalScore);

        if (isNewRecord)
        {
            PlayerPrefs.SetInt(highScoreKey, totalScore);
            PlayerPrefs.Save();
        }

        // タイトルのランキングにも記録する（名前はタイトルのランキング画面で入れたもの）
        RankingStore.Submit(totalScore);

        GameResultData.SetResult(
            isClear: isClear,
            score: totalScore,
            elapsedSeconds: elapsedSeconds,
            defeatedCount: defeatedCount,
            stealthKillCount: _scoreManager.StealthKillCount,
            highestComboMultiplier: _scoreManager.HighestComboMultiplier,
            bossElapsedSeconds: bossElapsedSeconds,
            bossTimeBonus: bossTimeBonus,
            hasBossTime: hasBossTime,
            highScore: highScore,
            isNewRecord: isNewRecord,
            stageSceneName: stageSceneName);

        StopGameplay();
        StartCoroutine(LoadResultSceneAfterDelay());
    }

    private void StopGameplay()
    {
        if (_behavioursToDisableOnEnd != null)
        {
            foreach (MonoBehaviour behaviour in _behavioursToDisableOnEnd)
            {
                // 自分自身を止めると、リザルトへ移るコルーチンまで止まってしまう。
                if (behaviour != null && behaviour != this)
                {
                    behaviour.enabled = false;
                }
            }
        }

        // 自機・敵・弾など、時間で動くものをまとめて止める。
        Time.timeScale = 0f;
    }

    private IEnumerator LoadResultSceneAfterDelay()
    {
        // Time.timeScaleが0でも待てるように、実時間で待つ。
        yield return new WaitForSecondsRealtime(_resultDelaySeconds);

        // 次のシーンが止まったまま始まらないよう、遷移前に速度を戻す。
        Time.timeScale = 1f;
        SceneManager.LoadScene(_resultSceneName);
    }
}
