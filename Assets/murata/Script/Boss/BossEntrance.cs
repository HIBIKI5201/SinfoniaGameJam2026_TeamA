using System;
using UnityEngine;

// ボスの登場。画面の右の外から泳いで入ってきて、決めた位置で止まる
// ボスの Prefab の一番上に付ける。BossBattleStarter が Enter を呼ぶ
public class BossEntrance : MonoBehaviour
{
    // 止まる位置に着くまでの秒数
    [SerializeField] private float _duration = 3f;

    // 登場が終わってから動き始めるスクリプト（攻撃・提灯の回転など）。登場中は止めておく
    // ボスの本体や攻撃を作ったら、ここに入れる
    [SerializeField] private MonoBehaviour[] _enableOnArrive = new MonoBehaviour[0];

    // 登場の始まりと終わりの位置
    private Vector2 _from;
    private Vector2 _to;

    // 登場が始まってからの秒数
    private float _elapsed;

    // 登場の途中か
    private bool _isEntering;

    // 止まる位置に着いたか
    public bool HasArrived { get; private set; }

    // 止まる位置に着いたときに呼ばれる
    public event Action Arrived;

    /// <summary>
    /// 登場が終わるまで、攻撃などのスクリプトを止めておく。
    /// </summary>
    private void Awake()
    {
        SetArriveScriptsEnabled(false);
    }

    /// <summary>
    /// 今の位置から、指定した位置まで泳いで入ってくる。
    /// </summary>
    public void Enter(Vector2 stopPosition)
    {
        _from = transform.position;
        _to = stopPosition;
        _elapsed = 0f;
        _isEntering = true;
        HasArrived = false;
    }

    /// <summary>
    /// 止まる位置に向かって進める。最後はゆっくりになって止まる。
    /// </summary>
    private void Update()
    {
        if (!_isEntering) return;

        _elapsed += Time.deltaTime;
        float t = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 1f;

        // 最初は速く、着く前にゆっくりにする
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        transform.position = Vector2.Lerp(_from, _to, eased);

        if (t >= 1f)
        {
            Arrive();
        }
    }

    /// <summary>
    /// 登場を終わらせ、止めておいたスクリプトを動かす。
    /// </summary>
    private void Arrive()
    {
        _isEntering = false;
        HasArrived = true;
        SetArriveScriptsEnabled(true);
        Arrived?.Invoke();
    }

    /// <summary>
    /// 登場が終わってから動くスクリプトを、まとめて動かす・止める。
    /// </summary>
    private void SetArriveScriptsEnabled(bool enabled)
    {
        foreach (MonoBehaviour script in _enableOnArrive)
        {
            if (script != null)
            {
                script.enabled = enabled;
            }
        }
    }
}
