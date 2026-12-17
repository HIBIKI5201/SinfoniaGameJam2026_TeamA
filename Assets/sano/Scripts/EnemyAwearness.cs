using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class EnemyAwearness : MonoBehaviour
{
    [Header("現在の状態")]
    [SerializeField] private AwarenessState _state = AwarenessState.Normal;
    /// <summary>読み取り専用のプロパティにしている</summary>
    public AwarenessState CurrentState => _state;

    [Header("ゲージ設定")]
    [SerializeField] float _alertGauge = 0f;
    [SerializeField] float _gaugeSpeed = 50f;
    [Tooltip("一度「！」になったら、光から出ても「！」のままにするか（仕様書：見つかったら襲ってくる）")]
    [SerializeField] bool _stayAlerted = true;
    [Tooltip("光から出てから、ゲージが減り始めるまでの秒数。そのあいだはゲージがそのまま残る")]
    [SerializeField] float _decayDelay = 3f;
    bool _isPlayerInSight = false;
    // 最後に光に入っていた（または弾の光で気づいた）ときからの秒数
    float _timeSinceSeen = 0f;
    /// <summary>ゲージの割合(読み取り専用)</summary>
    public float GaugeNormalized => _alertGauge / 100f;

    /// <summary>状態が変わったことを外部に知らせるイベント</summary>
    [Header("通知するイベント")]
    public UnityEvent<AwarenessState> OnStateChange;
    //ゲージの割合を通知
    public UnityEvent<float> OnGaugeChanged;

    void Start()
    {
        OnStateChange?.Invoke(_state);
        OnGaugeChanged?.Invoke(GaugeNormalized);//初期値をUIに反映
    }
    void Update()
    {
        // 一度見つけたら、もう戻らない
        if (_stayAlerted && _state == AwarenessState.Alerted) return;

        float prevGauge = _alertGauge;

        if(_isPlayerInSight)
        {
            _alertGauge += _gaugeSpeed * Time.deltaTime;
            _timeSinceSeen = 0f;
        }
        else
        {
            // 光から出ても、しばらくはゲージを減らさない（Decay Delay 秒たったら減り始める）
            _timeSinceSeen += Time.deltaTime;
            if (_timeSinceSeen >= _decayDelay)
            {
                _alertGauge -= _gaugeSpeed * 0.5f * Time.deltaTime;
            }
        }
        _alertGauge = Mathf.Clamp(_alertGauge, 0f, 100f);

        //ゲージの値が変わった時だけUIへ通知する
        if(!Mathf.Approximately(prevGauge, _alertGauge))
        {
            OnGaugeChanged?.Invoke(GaugeNormalized);
        }
        AwarenessState stateNext = AwarenessState.Normal;
        if(_alertGauge >= 100f) stateNext = AwarenessState.Alerted;
        else if(_alertGauge > 0f) stateNext = AwarenessState.Suspicious;

        SetState(stateNext);
    }
    
    // 敵の気づき具合（通常・？・！）を持つ。敵のプレハブに付ける

    /// <summary>
    /// 気づき具合を変えて、ほかの機能に知らせる。状態を変えるときは必ずここを通す。
    /// </summary>
    public void SetState(AwarenessState newState)
    {
        // 同じ状態なら何もしない（毎フレーム知らせないように）
        if (_state == newState) return;
        _state = newState;

        Debug.Log($"{gameObject.name}の状態が{newState}に変わりました!");
        // 状態が変わったことをみんなに知らせる（画面の縁の色・音が受け取る）
        GameEvents.RaiseAwarenessChanged(newState);
        // どの敵がどの状態かを置いておく（ライトの縁の弧が読む）
        EnemyAwarenessBoard.SetState(transform, newState);
        OnStateChange?.Invoke(newState);
    }

    public void SetPlayerInSight(bool inSight)
    {
        _isPlayerInSight = inSight;
    }

    /// <summary>
    /// ゲージを少しだけ足す（弾の光に入ったとき、すぐ「？」にするため）。「！」にはしない。
    /// </summary>
    public void Notice(float amount)
    {
        if (_state == AwarenessState.Alerted || amount <= 0f) return;

        // 満タン（100）にはしない。満タンにするのは光に入り続けたときと ForceAlert だけ
        _alertGauge = Mathf.Min(_alertGauge + amount, 99f);
        _timeSinceSeen = 0f;
        OnGaugeChanged?.Invoke(GaugeNormalized);
        SetState(AwarenessState.Suspicious);
    }

    /// <summary>
    /// ゲージを 0 に戻して、気づいていない状態に戻す（ボスが暗闇に潜り直したとき）。
    /// </summary>
    public void ResetToNormal()
    {
        _alertGauge = 0f;
        _timeSinceSeen = 0f;
        _isPlayerInSight = false;
        OnGaugeChanged?.Invoke(GaugeNormalized);
        SetState(AwarenessState.Normal);
    }

    /// <summary>
    /// ゲージを飛ばして、すぐ「！」にする（チョウチンアンコウの提灯の光に自機が入ったとき）。
    /// </summary>
    public void ForceAlert()
    {
        if (_state == AwarenessState.Alerted) return;

        _alertGauge = 100f;
        OnGaugeChanged?.Invoke(GaugeNormalized);
        SetState(AwarenessState.Alerted);
    }

}
