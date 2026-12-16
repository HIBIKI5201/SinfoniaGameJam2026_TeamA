using UnityEngine;

// シーンに 1 つ置くと、そのシーンが始まったときに BGM を切り替える。
// タイトル・ステージ選択・道中・リザルトなど、各シーンに置いて流す曲を選ぶ。
// 道中のシーンでは「ゲームのイベントで切り替える」をオンにすると、
// ボス戦が始まったらボスの曲にし、ボスを倒したときと自機がやられたときは BGM を止める。
public class SceneBgm : MonoBehaviour
{
    [SerializeField, Tooltip("このシーンで流す BGM")]
    private BgmType _bgm = BgmType.Stage;

    [SerializeField, Tooltip("曲を切り替えるときのフェードの秒数（0 ならすぐ切り替える）"), Min(0f)]
    private float _fadeSeconds = LumenSound.DefaultFadeSeconds;

    [SerializeField, Tooltip("道中のシーンだけオン。ボス戦の開始・ボス撃破・自機がやられたときに BGM を切り替える")]
    private bool _switchOnGameEvents;

    private void OnEnable()
    {
        if (!_switchOnGameEvents) return;
        GameEvents.OnBossStarted += HandleBossStarted;
        GameEvents.OnBossDefeated += HandleBattleEnded;
        GameEvents.OnPlayerDied += HandleBattleEnded;
    }

    private void OnDisable()
    {
        GameEvents.OnBossStarted -= HandleBossStarted;
        GameEvents.OnBossDefeated -= HandleBattleEnded;
        GameEvents.OnPlayerDied -= HandleBattleEnded;
    }

    private void Start()
    {
        LumenSound.PlayBgm(_bgm, _fadeSeconds);
    }

    /// <summary>
    /// ボス戦が始まったら、ボスの曲に切り替える。
    /// </summary>
    private void HandleBossStarted()
    {
        LumenSound.PlayBgm(BgmType.Boss, _fadeSeconds);
    }

    /// <summary>
    /// ボスを倒したときと自機がやられたときは、BGM を止めてクリアやゲームオーバーの効果音を目立たせる。
    /// </summary>
    private void HandleBattleEnded()
    {
        LumenSound.StopBgm(_fadeSeconds);
    }

    [ContextMenu("テスト：ボス戦を始める")]
    private void TestBossStarted()
    {
        GameEvents.RaiseBossStarted();
    }

    [ContextMenu("テスト：ボスを倒す")]
    private void TestBossDefeated()
    {
        GameEvents.RaiseBossDefeated();
    }

    [ContextMenu("テスト：自機がやられる")]
    private void TestPlayerDied()
    {
        GameEvents.RaisePlayerDied();
    }
}
