using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// プレイヤーの HP を管理する。
/// 当たったものによって減る量が変わる（体当たり・弾など、当たる側が決める）。
/// 金色の魚を倒すと HP が回復する。
/// </summary>
public class PlayerLife : MonoBehaviour
{
    // HP の最大値（ゲーム開始時の HP）。Unity が古い値をおぼえて上書きしないように、Inspector には出さずにここで決める
    private const int StartMaxHp = 100;
    private int _startMaxHp = StartMaxHp;

    [Tooltip("減る量を指定しないで当たったとき（Inspector のテスト被弾など）に減る HP")]
    [SerializeField] private int _defaultDamage = 20;

    [Tooltip("金色の魚を倒したときに回復する HP")]
    [SerializeField] private int _goldFishHeal = 30;

    [Tooltip("被弾したあと、当たっても HP が減らない時間（秒）")]
    [SerializeField] private float _invincibleSeconds = 1f;

    [Tooltip("無敵の間に、表示と非表示を切り替える間隔（秒）")]
    [SerializeField] private float _blinkInterval = 0.1f;

    [Tooltip("点滅させる潜水艇の見た目。空なら同じオブジェクトの SpriteRenderer を使う")]
    [SerializeField] private SpriteRenderer _spriteRenderer;

    // 現在の HP
    private int _currentHp;

    // 無敵が終わる時刻（Time.time）
    private float _invincibleEndTime;

    /// <summary>
    /// HP が変わったときに知らせる（今の HP, 最大 HP）。HUD のバーなどで使う。
    /// </summary>
    public event Action<int, int> HpChanged;

    /// <summary>
    /// HP が回復したときに知らせる（回復した量）。HUD の演出などで使う。
    /// </summary>
    public event Action<int> Healed;

    /// <summary>
    /// 現在の HP を取得する。
    /// </summary>
    public int CurrentHp => _currentHp;

    /// <summary>
    /// HP の最大値を取得する。
    /// </summary>
    public int MaxHp => _startMaxHp;

    /// <summary>
    /// 今、被弾後の無敵時間中かを取得する。
    /// </summary>
    public bool IsInvincible => Time.time < _invincibleEndTime;

    private void Awake()
    {
        // 最大 HP から始める
        _startMaxHp = StartMaxHp;
        _currentHp = _startMaxHp;

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void OnEnable()
    {
        EnemyTakeDamage.Defeated += OnEnemyDefeated;
    }

    private void OnDisable()
    {
        EnemyTakeDamage.Defeated -= OnEnemyDefeated;
    }

    /// <summary>
    /// 決まった量（Default Damage）だけ HP を減らす。
    /// </summary>
    public void LoseLife()
    {
        TakeDamage(_defaultDamage);
    }

    /// <summary>
    /// プレイヤーが攻撃を受け、HP を減らす。無敵時間中は何もしない。
    /// </summary>
    public void TakeDamage(int damage)
    {
        // HP が 0 なら、それ以上減らさない
        if (_currentHp <= 0 || damage <= 0)
        {
            return;
        }

        // 無敵時間中なら、当たっても HP を減らさない
        if (IsInvincible)
        {
            return;
        }

        // 被弾したことを通知する
        GameEvents.RaisePlayerHit();

        _currentHp = Mathf.Max(_currentHp - damage, 0);
        HpChanged?.Invoke(_currentHp, _startMaxHp);
        Debug.Log($"残り HP：{_currentHp}");

        // HP が 0 になったらゲームオーバーを通知する
        if (_currentHp == 0)
        {
            GameEvents.RaisePlayerDied();
            Debug.Log("ゲームオーバーを通知");
            return;
        }

        // 無敵時間を始めて、その間点滅させる
        _invincibleEndTime = Time.time + _invincibleSeconds;
        StartCoroutine(BlinkWhileInvincible());
    }

    /// <summary>
    /// HP を回復する。最大値は超えない。HP が 0（ゲームオーバー後）なら何もしない。
    /// </summary>
    public void Heal(int amount)
    {
        if (_currentHp <= 0 || amount <= 0 || _currentHp >= _startMaxHp)
        {
            return;
        }

        int before = _currentHp;
        _currentHp = Mathf.Min(_currentHp + amount, _startMaxHp);
        HpChanged?.Invoke(_currentHp, _startMaxHp);
        Healed?.Invoke(_currentHp - before);
    }

    /// <summary>
    /// 金色の魚が倒されたら回復する。
    /// </summary>
    private void OnEnemyDefeated(EnemyTakeDamage enemy, bool isStealth)
    {
        if (enemy != null && enemy.Type == EnemyType.GoldFish)
        {
            Heal(_goldFishHeal);
        }
    }

    /// <summary>
    /// 無敵時間の間、潜水艇の表示と非表示を切り替え続ける。終わったら必ず表示に戻す。
    /// </summary>
    private IEnumerator BlinkWhileInvincible()
    {
        if (_spriteRenderer == null)
        {
            yield break;
        }

        while (IsInvincible)
        {
            _spriteRenderer.enabled = !_spriteRenderer.enabled;
            yield return new WaitForSeconds(_blinkInterval);
        }

        _spriteRenderer.enabled = true;
    }

    /// <summary>
    /// 敵の攻撃がまだなくても試せるように、Inspector の右上の︙から被弾させる。プレイ中だけ使う。
    /// </summary>
    [ContextMenu("テスト：被弾する")]
    private void TestLoseLife()
    {
        LoseLife();
    }

    /// <summary>
    /// Inspector の右上の︙から回復させる。プレイ中だけ使う。
    /// </summary>
    [ContextMenu("テスト：回復する")]
    private void TestHeal()
    {
        Heal(_goldFishHeal);
    }
}
