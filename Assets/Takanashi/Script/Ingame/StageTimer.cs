using UnityEngine;

/// <summary>
/// ステージ開始からの経過時間を測る。
/// GameFlowControllerが終了時に読み取り、リザルトへ渡す。
/// </summary>
public class StageTimer : MonoBehaviour
{
    private float _startTime;
    private float _stoppedElapsedSeconds;
    private bool _isRunning;

    /// <summary>現在の経過時間（秒）。止めた後は止めた時点の値を返す。</summary>
    public float ElapsedSeconds => _isRunning
        ? Time.time - _startTime
        : _stoppedElapsedSeconds;

    private void Start()
    {
        StartTimer();
    }

    /// <summary>
    /// 時間の計測を最初から始める。ステージ開始時に呼ぶ。
    /// </summary>
    public void StartTimer()
    {
        _startTime = Time.time;
        _stoppedElapsedSeconds = 0f;
        _isRunning = true;
    }

    /// <summary>
    /// 時間の計測を止め、止めた時点の経過時間を返す。
    /// </summary>
    /// <returns>ステージ開始から止めるまでの秒数。</returns>
    public float StopTimer()
    {
        if (_isRunning)
        {
            _stoppedElapsedSeconds = Time.time - _startTime;
            _isRunning = false;
        }

        return _stoppedElapsedSeconds;
    }
}
