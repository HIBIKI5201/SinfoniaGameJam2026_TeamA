using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 個人用シーンで、キー入力からGameEventsを発火させる確認用スクリプト。
/// mainのシーンには置かないこと。
/// </summary>
//1：スケルトン通常撃破
//2：スケルトン、ステルスキル
//3：アンコウ通常撃破
//4：アンコウ、ステルスキル
//H：被弾
//R：スコアリセット
//5〜9：ボス怒りレベル1〜5
//G：プレイヤー死亡
//C：ボス撃破
//B：ボス戦開始
public class GameEventsDebugInput : MonoBehaviour
{
    [SerializeField] private ScoreManager _scoreManager;

    private void Awake()
    {
        if (_scoreManager == null)
        {
            Debug.LogError("GameEventsDebugInputにScoreManagerが設定されていません。", this);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            GameEvents.RaiseEnemyKilled(EnemyType.SkeletonFish, false, Vector2.zero);
        }

        if (keyboard.digit2Key.wasPressedThisFrame)
        {
            GameEvents.RaiseEnemyKilled(EnemyType.SkeletonFish, true, Vector2.zero);
        }

        if (keyboard.digit3Key.wasPressedThisFrame)
        {
            GameEvents.RaiseEnemyKilled(EnemyType.Anglerfish, false, Vector2.zero);
        }

        if (keyboard.digit4Key.wasPressedThisFrame)
        {
            GameEvents.RaiseEnemyKilled(EnemyType.Anglerfish, true, Vector2.zero);
        }

        if (keyboard.hKey.wasPressedThisFrame)
        {
            GameEvents.RaisePlayerHit();
        }

        if (keyboard.rKey.wasPressedThisFrame && _scoreManager != null)
        {
            _scoreManager.ResetScore();
        }

        if (keyboard.gKey.wasPressedThisFrame)
        {
            GameEvents.RaisePlayerDied();
        }

        // Bでボス戦を開始し、時間を空けてからCで倒すと、タイムボーナスを確認できる。
        if (keyboard.bKey.wasPressedThisFrame)
        {
            GameEvents.RaiseBossStarted();
        }

        if (keyboard.cKey.wasPressedThisFrame)
        {
            GameEvents.RaiseBossDefeated();
        }

        // 数字キー5〜9で、ボスの怒りレベル1〜5を送る。
        if (keyboard.digit5Key.wasPressedThisFrame)
        {
            GameEvents.RaiseBossAngerChanged(1);
        }

        if (keyboard.digit6Key.wasPressedThisFrame)
        {
            GameEvents.RaiseBossAngerChanged(2);
        }

        if (keyboard.digit7Key.wasPressedThisFrame)
        {
            GameEvents.RaiseBossAngerChanged(3);
        }

        if (keyboard.digit8Key.wasPressedThisFrame)
        {
            GameEvents.RaiseBossAngerChanged(4);
        }

        if (keyboard.digit9Key.wasPressedThisFrame)
        {
            GameEvents.RaiseBossAngerChanged(5);
        }
    }
}
