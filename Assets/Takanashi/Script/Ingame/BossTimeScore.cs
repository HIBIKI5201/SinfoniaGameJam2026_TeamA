using UnityEngine;

/// <summary>
/// ボス戦のタイムを測り、倒すまでの時間からタイムボーナスを計算する。
/// ボスがGameEventsで開始を知らせ、GameFlowControllerが撃破時に結果を受け取る。
/// ステージのシーンに1つ置く。
/// </summary>
public class BossTimeScore : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float _referenceSeconds = 90f;
    [SerializeField, Min(0)] private int _referenceScore = 1000;
    [SerializeField, Min(0.01f)] private float _scorePerSecond = 20f;
    [SerializeField, Min(0)] private int _minimumScore = 0;

    private float _elapsedSeconds;
    private int _timeBonus;
    private bool _hasStarted;
    private bool _hasFinished;
    private bool _hasRecordedTime;
    private bool _isTiming;
    private bool _isPaused;

    /// <summary>ボス戦が始まっているかどうか。HUDがタイム表示を出す判断に使う。</summary>
    public bool HasStarted => _hasStarted;

    /// <summary>ボス戦のタイムが記録されているかどうか。</summary>
    public bool HasRecordedTime => _hasRecordedTime;

    /// <summary>ボス戦開始からの経過時間（秒）。撃破後は止まった値を返す。</summary>
    public float ElapsedSeconds => _elapsedSeconds;

    /// <summary>ボス撃破時のタイムボーナス。撃破前は0。</summary>
    public int TimeBonus => _timeBonus;

    private void Awake()
    {
        if (_referenceSeconds <= 0f || _referenceScore < 0 ||
            _scorePerSecond <= 0f || _minimumScore < 0)
        {
            Debug.LogError("BossTimeScoreの基準タイムまたは点数の設定が正しくありません。", this);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnBossStarted += OnBossStarted;
    }

    private void Update()
    {
        if (!_isTiming || _isPaused)
        {
            return;
        }

        // Time.deltaTimeはポーズ中（Time.timeScaleが0）に0になるため、
        // ポーズしていた時間はボス戦タイムに含まれない。
        _elapsedSeconds += Time.deltaTime;
    }

    private void OnDisable()
    {
        GameEvents.OnBossStarted -= OnBossStarted;
    }

    /// <summary>
    /// ボス戦タイムの計測を一時停止または再開する。
    /// Time.timeScaleを0にするポーズでは呼ばなくても止まるが、
    /// 別の方法でポーズする場合は、ポーズ側から呼ぶ。
    /// </summary>
    /// <param name="isPaused">一時停止する場合はtrue、再開する場合はfalse。</param>
    public void SetPaused(bool isPaused)
    {
        _isPaused = isPaused;
    }

    /// <summary>
    /// ボス戦を終了し、記録したタイムからタイムボーナスを計算して返す。
    /// GameFlowControllerがボス撃破イベントを受け取ったときに呼ぶ。
    /// </summary>
    /// <returns>加算するタイムボーナス。開始イベントを受け取っていない場合は0。</returns>
    public int CompleteBossBattle()
    {
        if (_hasFinished)
        {
            return _timeBonus;
        }

        _hasFinished = true;
        _isTiming = false;

        if (!_hasStarted)
        {
            Debug.LogWarning("ボス戦開始イベントを受け取っていないため、タイムボーナスを計算できませんでした。", this);
            _elapsedSeconds = 0f;
            _timeBonus = 0;
            return _timeBonus;
        }

        _hasRecordedTime = true;
        _timeBonus = CalculateTimeBonus(_elapsedSeconds);
        return _timeBonus;
    }

    /// <summary>
    /// ボス戦タイムからタイムボーナスを計算する。
    /// 基準タイムちょうどで基準点になり、1秒早いごとに設定した点数が増え、
    /// 1秒遅いごとに同じ点数が減る。最低点より下にはならない。
    /// </summary>
    /// <param name="elapsedSeconds">ボス戦開始から撃破までの秒数。</param>
    /// <returns>タイムボーナス。</returns>
    public int CalculateTimeBonus(float elapsedSeconds)
    {
        float secondsDifference = _referenceSeconds - Mathf.Max(0f, elapsedSeconds);
        float score = _referenceScore + secondsDifference * _scorePerSecond;
        return Mathf.Max(_minimumScore, Mathf.RoundToInt(score));
    }

    /// <summary>
    /// ボス戦タイムとタイムボーナスを初期状態へ戻す。
    /// 同じシーンでステージをやり直すときに呼ぶ。
    /// </summary>
    public void ResetBossTime()
    {
        _elapsedSeconds = 0f;
        _timeBonus = 0;
        _hasStarted = false;
        _hasFinished = false;
        _hasRecordedTime = false;
        _isTiming = false;
        _isPaused = false;
    }

    private void OnBossStarted()
    {
        // 開始イベントが重なって届いても、計測を最初からやり直さない。
        if (_hasStarted || _hasFinished)
        {
            return;
        }

        _hasStarted = true;
        _isTiming = true;
        _elapsedSeconds = 0f;
    }
}
