// 雑魚敵の種類。スコアの点数を決めるのに使う（スケルトン 100点 ／ アンコウ 300点 ／ 金色の魚 500点）。
// ボスはここに入れず、GameEvents.OnBossDefeated で別に扱う。
public enum EnemyType
{
    // スケルトンフィッシュ。光を持たず、一撃で倒せる
    SkeletonFish,
    // チョウチンアンコウ。提灯を持ち、HP が多い
    Anglerfish,
    // 金色のボーナス魚。光が当たると逃げ回る。倒すと点数が高い（増やすときは一番下に足す。途中に入れると Prefab の種類がずれる）
    GoldFish,
}
