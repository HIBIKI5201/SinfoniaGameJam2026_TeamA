// 光の種類。敵は「どの光に入ったか」で反応を変える。
// 例：Lantern（提灯）に入ると一発で「！」、BulletLight（弾）に入るとすぐ「？」。
public enum LightKind
{
    // 潜水艇のライト。自機の周りを常に照らす
    PlayerLight,
    // 弾の周りの光
    BulletLight,
    // チョウチンアンコウの提灯の光
    Lantern,
    // ボスのサーチライト
    Searchlight,
}
