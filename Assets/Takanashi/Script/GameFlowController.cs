using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ゲームの終わり方を決める。
/// 残機0のイベントでゲームオーバー、ボス撃破のイベントでクリアにし、
/// ボスのタイムボーナスを加えたスコアとタイムを保存してからリザルト画面へ移る。
/// </summary>
public class GameFlowController : MonoBehaviour
{
    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private StageTimer _stageTimer;
    [SerializeField] private BossTimeScore _bossTimeScore;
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

        GameResultData.SetResult(
            isClear,
            _scoreManager.Score,
            elapsedSeconds,
            bossElapsedSeconds,
            bossTimeBonus,
            hasBossTime);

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
