// 敵がプレイヤーにどれだけ気づいているか（発見システムの3段階）。
// 変える人：敵（Bさん）。変わったら GameEvents.RaiseAwarenessChanged で知らせる。
// 読む人：マーク表示・画面の縁の色（Bさん・Cさん）。
public enum AwarenessState
{
    // 通常。気づいていない。不意打ちできる
    Normal,
    // ？ 警戒。光に入ってゲージがたまっている
    Suspicious,
    // ！ 発見。目が赤く光り、襲ってくる
    Alerted,
}
