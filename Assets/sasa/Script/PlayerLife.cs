
using System.Collections;
using UnityEngine;

/// <summary>
/// プレイヤーの残機を管理する。
/// </summary>
public class PlayerLife : MonoBehaviour
{
    // Inspectorから設定する初期残機数
    [SerializeField] private int _initialLives = 3;

    // 被弾したあと、当たっても残機が減らない時間（秒）
    [SerializeField] private float _invincibleTime = 1.5f;

    // 無敵の間に、表示と非表示を切り替える間隔（秒）
    [SerializeField] private float _blinkInterval = 0.1f;

    // 点滅させる潜水艇の見た目。空なら同じオブジェクトの SpriteRenderer を使う
    [SerializeField] private SpriteRenderer _spriteRenderer;

    // 現在の残機数
    private int _currentLives;

    // 無敵が終わる時刻（Time.time）
    private float _invincibleEndTime;

    /// <summary>
    /// 現在の残機数を取得する。
    /// </summary>
    public int CurrentLives => _currentLives;

    /// <summary>
    /// 今、被弾後の無敵時間中かを取得する。
    /// </summary>
    public bool IsInvincible => Time.time < _invincibleEndTime;

    private void Awake()
    {
        // 初期残機数を現在の残機数に設定する
        _currentLives = _initialLives;

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    /// <summary>
    /// プレイヤーが攻撃を受け、残機を1減らす。無敵時間中は何もしない。
    /// </summary>
    public void LoseLife()
    {
        // 残機が0なら、それ以上減らさない
        if (_currentLives <= 0)
        {
            return;
        }

        // 無敵時間中なら、当たっても残機を減らさない
        if (IsInvincible)
        {
            return;
        }

        // 被弾したことを通知する
        GameEvents.RaisePlayerHit();

        // 残機を1減らす
        _currentLives--;

        // 現在の残機数をConsoleに表示する
        Debug.Log($"残り残機：{_currentLives}");

        // 残機が0になったらゲームオーバーを通知する
        if (_currentLives == 0)
        {
            GameEvents.RaisePlayerDied();
            Debug.Log("ゲームオーバーを通知");
            return;
        }

        // 無敵時間を始めて、その間点滅させる
        _invincibleEndTime = Time.time + _invincibleTime;
        StartCoroutine(BlinkWhileInvincible());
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
}
