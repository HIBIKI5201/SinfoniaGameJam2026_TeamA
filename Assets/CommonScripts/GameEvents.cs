using System;
using UnityEngine;

// ゲーム中のできごとを、ほかの機能に知らせる場所。
// 知らせる人は Raise〜 を呼び、受け取る人は On〜 に登録する。
// 受け取る側は OnEnable で登録（+=）し、OnDisable で必ず解除（-=）すること。
// 解除しないと、消えたオブジェクトが呼ばれてエラーになる。
//
// 使い方の例：
//   private void OnEnable()  { GameEvents.OnEnemyKilled += HandleEnemyKilled; }
//   private void OnDisable() { GameEvents.OnEnemyKilled -= HandleEnemyKilled; }
//   private void HandleEnemyKilled(EnemyType type, bool isStealth, Vector2 position) { ... }
public static class GameEvents
{
    // 雑魚敵が倒れた。知らせる：敵（Bさん）／受け取る：スコア（Cさん）・音（Aさん）
    public static event Action<EnemyType, bool, Vector2> OnEnemyKilled;

    // 自機が敵の攻撃を受けた。知らせる：自機（Aさん）／受け取る：残機表示（Cさん）・音（Aさん）
    public static event Action OnPlayerHit;

    // 残機が 0 になった。知らせる：自機（Aさん）／受け取る：ゲームオーバー画面（Cさん）
    public static event Action OnPlayerDied;

    // ボス戦が始まった。知らせる：ボス（Bさん）／受け取る：スクロール停止・ボス表示・BGM
    public static event Action OnBossStarted;

    // ボスの怒りレベル（1〜5）が変わった。知らせる：ボス（Bさん）／受け取る：画面の縁の色・ゲージ表示（Cさん）
    public static event Action<int> OnBossAngerChanged;

    // ボスを倒した。知らせる：ボス（Bさん）／受け取る：タイム集計・リザルト（Cさん）
    public static event Action OnBossDefeated;

    // 敵の気づき具合が変わった。知らせる：敵（Bさん）／受け取る：画面の縁の色（Cさん）・音（Aさん）
    public static event Action<AwarenessState> OnAwarenessChanged;

    /// <summary>雑魚敵が倒れたことを知らせる。</summary>
    /// <param name="type">倒れた敵の種類。</param>
    /// <param name="isStealth">「！」になる前に倒したら true（ステルスキル ×2 に使う）。</param>
    /// <param name="position">倒れた位置。</param>
    public static void RaiseEnemyKilled(EnemyType type, bool isStealth, Vector2 position)
    {
        OnEnemyKilled?.Invoke(type, isStealth, position);
    }

    /// <summary>自機が攻撃を受けたことを知らせる。</summary>
    public static void RaisePlayerHit()
    {
        OnPlayerHit?.Invoke();
    }

    /// <summary>残機が 0 になったことを知らせる。</summary>
    public static void RaisePlayerDied()
    {
        OnPlayerDied?.Invoke();
    }

    /// <summary>ボス戦が始まったことを知らせる。</summary>
    public static void RaiseBossStarted()
    {
        OnBossStarted?.Invoke();
    }

    /// <summary>ボスの怒りレベルが変わったことを知らせる。</summary>
    /// <param name="level">新しい怒りレベル（1〜5）。</param>
    public static void RaiseBossAngerChanged(int level)
    {
        OnBossAngerChanged?.Invoke(level);
    }

    /// <summary>ボスを倒したことを知らせる。</summary>
    public static void RaiseBossDefeated()
    {
        OnBossDefeated?.Invoke();
    }

    /// <summary>敵の気づき具合が変わったことを知らせる。</summary>
    /// <param name="state">新しい状態。</param>
    public static void RaiseAwarenessChanged(AwarenessState state)
    {
        OnAwarenessChanged?.Invoke(state);
    }

    // Play を押すたびにドメインが読み直されない設定なので、
    // 前の再生で登録されたまま残った受け取り先を、再生の始めに全部消しておく
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        OnEnemyKilled = null;
        OnPlayerHit = null;
        OnPlayerDied = null;
        OnBossStarted = null;
        OnBossAngerChanged = null;
        OnBossDefeated = null;
        OnAwarenessChanged = null;
    }
}
