using System;
using UnityEngine;

// ボスの怒りゲージ（0〜1）と怒りレベル（1〜5）
// 自機が提灯の光（サーチライト / 周回の丸い光）に入っている間ゲージがたまり、満タンでレベル +1（ゲージは 0 に戻る）
// ほかに上がるのは、ボスの HP が半分（Hp Raise Ratio）を下回ったときの 1 回だけ。攻撃を当てたり提灯を消したりしても上がらない。レベルは 5 で止まる
// レベルが変わったら GameEvents.RaiseBossAngerChanged で知らせる（弾の数・画面の縁の色・UI・音が受け取る）
// ボスの Prefab の一番上（BossHealth と同じところ）に付ける
[RequireComponent(typeof(BossHealth))]
public class BossAnger : MonoBehaviour
{
    // 怒りレベルの上限
    private const int MaxLevel = 5;

    [SerializeField, Tooltip("光に入っている間、1 秒あたりにたまるゲージの量。0.5 なら 2 秒入り続けると満タン")] private float _gaugePerSecond = 0.5f;

    [SerializeField, Tooltip("光から出ている間、1 秒あたりに減るゲージの量。0 なら減らない")] private float _gaugeDecayPerSecond = 0.1f;

    [SerializeField, Tooltip("ボスの HP がこの割合を下回ったとき、怒りレベルを 1 回だけ +1 する。0.5 なら半分。0 なら HP では上がらない"), Range(0f, 1f)] private float _hpRaiseRatio = 0.5f;

    [SerializeField, Tooltip("登場中も光に入ったらゲージをためるか。オフなら登場が終わってからたまる")] private bool _fillDuringEntrance = false;

    private BossHealth _health;
    private BossEntrance _entrance;

    // 自機の体の当たり判定（光に触れているかを調べる相手）
    private Collider2D _playerBody;

    // HP が半分を下回ってレベルを上げたか（1 回だけにするため）
    private bool _hasRaisedByHp;

    // 今の怒りゲージ（0〜1）
    public float Gauge { get; private set; }

    // 今の怒りレベル（1〜5）
    public int Level { get; private set; } = 1;

    // 自機が今、提灯の光に入っているか
    public bool IsPlayerInLight { get; private set; }

    // 怒りレベルが変わった。引数は新しいレベル（GameEvents と同じものを、ボスから直接受け取りたいとき用）
    public event Action<int> LevelChanged;

    // 怒りゲージが変わった。引数は今のゲージ（0〜1）。受け取る：怒りゲージの表示
    public event Action<float> GaugeChanged;

    private void Awake()
    {
        _health = GetComponent<BossHealth>();
        _entrance = GetComponent<BossEntrance>();
    }

    private void OnEnable()
    {
        _health.HpChanged += OnHpChanged;
    }

    private void OnDisable()
    {
        _health.HpChanged -= OnHpChanged;
    }

    /// <summary>
    /// 最初のレベル（1）を知らせる。画面の縁の色などを合わせるため。
    /// </summary>
    private void Start()
    {
        GameEvents.RaiseBossAngerChanged(Level);
        LevelChanged?.Invoke(Level);
        GaugeChanged?.Invoke(Gauge);
    }

    /// <summary>
    /// 自機が光に入っているかを調べて、ゲージを増やしたり減らしたりする。
    /// </summary>
    private void Update()
    {
        if (_health.IsDefeated) return;

        IsPlayerInLight = CheckPlayerInLight();

        if (_entrance != null && !_entrance.HasArrived && !_fillDuringEntrance) return;

        if (IsPlayerInLight)
        {
            AddGauge(_gaugePerSecond * Time.deltaTime);
        }
        else if (_gaugeDecayPerSecond > 0f && Gauge > 0f)
        {
            SetGauge(Gauge - _gaugeDecayPerSecond * Time.deltaTime);
        }
    }

    /// <summary>
    /// ゲージを増やす。満タンになったらレベル +1 して 0 に戻す。レベル 5 では満タンで止める。
    /// </summary>
    public void AddGauge(float amount)
    {
        if (amount <= 0f) return;

        float gauge = Gauge + amount;
        if (gauge >= 1f)
        {
            if (Level < MaxLevel)
            {
                SetGauge(0f);
                AddLevel(1);
                return;
            }
            gauge = 1f;
        }
        SetGauge(gauge);
    }

    /// <summary>
    /// 怒りレベルを上げる（5 で止める）。変わったらほかの機能に知らせる（音は BossSound が鳴らす）。
    /// </summary>
    public void AddLevel(int amount)
    {
        int level = Mathf.Clamp(Level + amount, 1, MaxLevel);
        if (level == Level) return;

        Level = level;
        Debug.Log($"ボスの怒りレベル：{Level}");
        GameEvents.RaiseBossAngerChanged(Level);
        LevelChanged?.Invoke(Level);
    }

    /// <summary>
    /// HP が決めた割合を初めて下回ったときだけ、怒りレベルを 1 上げる。
    /// </summary>
    private void OnHpChanged(int hp, int maxHp)
    {
        if (_hasRaisedByHp || _hpRaiseRatio <= 0f || maxHp <= 0 || hp <= 0) return;
        if (hp >= maxHp * _hpRaiseRatio) return;

        _hasRaisedByHp = true;
        AddLevel(1);
    }

    /// <summary>
    /// ゲージを 0〜1 におさめて変え、変わったら知らせる。
    /// </summary>
    private void SetGauge(float gauge)
    {
        gauge = Mathf.Clamp01(gauge);
        if (Mathf.Approximately(gauge, Gauge)) return;

        Gauge = gauge;
        GaugeChanged?.Invoke(Gauge);
    }

    /// <summary>
    /// 点いている提灯の光（当たり判定）のどれかが、自機の体に触れているか。
    /// </summary>
    private bool CheckPlayerInLight()
    {
        if (_playerBody == null)
        {
            _playerBody = FindPlayerBody();
            if (_playerBody == null) return false;
        }

        foreach (BossLantern lantern in _health.Lanterns)
        {
            if (lantern == null || !lantern.IsLit) continue;

            // 点滅で消えている間は当たり判定もオフなので、触れていない扱いになる
            Collider2D area = lantern.GetComponent<Collider2D>();
            if (area != null && area.enabled && area.IsTouching(_playerBody)) return true;
        }
        return false;
    }

    /// <summary>
    /// 自機（PlayerLife）の体の当たり判定を探す。ライトなどの Trigger は体ではないので除く。
    /// </summary>
    private static Collider2D FindPlayerBody()
    {
        PlayerLife player = FindAnyObjectByType<PlayerLife>();
        if (player == null) return null;

        foreach (Collider2D collider in player.GetComponentsInChildren<Collider2D>())
        {
            if (!collider.isTrigger) return collider;
        }
        return null;
    }

    /// <summary>
    /// 試すとき用。怒りゲージを満タンにする（レベルが 1 上がる）。
    /// </summary>
    [ContextMenu("怒りゲージを満タンにする")]
    private void TestFillGauge()
    {
        AddGauge(1f);
    }
}
