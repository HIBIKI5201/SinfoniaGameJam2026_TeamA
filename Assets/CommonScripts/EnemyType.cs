// 雑魚敵の種類。スコアの点数を決めるのに使う（スケルトン 100点 ／ アンコウ 300点）。
// ボスはここに入れず、GameEvents.OnBossDefeated で別に扱う。
public enum EnemyType
{
    // スケルトンフィッシュ。光を持たず、一撃で倒せる
    SkeletonFish,
    // チョウチンアンコウ。提灯を持ち、HP が多い
    Anglerfish,
}
