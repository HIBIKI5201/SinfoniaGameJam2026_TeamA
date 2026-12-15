
using UnityEngine;

/// <summary>
/// プレイヤーの残機を管理する。
/// </summary>
public class PlayerLife : MonoBehaviour
{
    // Inspectorから設定する初期残機数
    [SerializeField] private int _initialLives = 3;

    // 現在の残機数
    private int _currentLives;

    /// <summary>
    /// 現在の残機数を取得する。
    /// </summary>
    public int CurrentLives => _currentLives;

    private void Awake()
    {
        // 初期残機数を現在の残機数に設定する
        _currentLives = _initialLives;
    }

    /// <summary>
    /// プレイヤーが攻撃を受け、残機を1減らす。
    /// </summary>
    public void LoseLife()
    {
        // 残機が0なら、それ以上減らさない
        if (_currentLives <= 0)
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
        }
    }
}
