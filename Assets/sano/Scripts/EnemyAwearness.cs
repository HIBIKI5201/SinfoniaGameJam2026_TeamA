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
    bool _isPlayerInSight = false;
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
        float prevGauge = _alertGauge;

        if(_isPlayerInSight)
        {
            _alertGauge += _gaugeSpeed * Time.deltaTime;
        }
        else
        {
            _alertGauge -= _gaugeSpeed * 0.5f * Time.deltaTime;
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

}
