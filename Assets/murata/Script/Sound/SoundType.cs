// 鳴らせる BGM の種類。LumenSound.PlayBgm にこれを渡す。
// 増やすときは一番下に足す（途中に入れると、SoundLibrary に入れた音がずれる）。
public enum BgmType
{
    Title,
    Stage,
    Boss,
    Result,
    StageSelect,
    GameOver,
    // ボスの HP が半分を切ったあと（あとから追加）
    BossPinch,
}

// 鳴らせる効果音の種類。LumenSound.PlaySe にこれを渡す。
// 増やすときは一番下に足す（途中に入れると、SoundLibrary に入れた音がずれる）。
public enum SeType
{
    // 自機
    Shot,
    Hit,
    EnemyKilled,
    // 敵の気づき具合
    Suspicious,
    Alerted,
    Charge,
    // 被弾・結果
    PlayerHit,
    GameOver,
    Clear,
    // ボス
    BossLanternOff,
    BossAngerUp,
    BossDefeated,
    // UI
    UiMove,
    UiDecide,
    UiCancel,
    // 自機（あとから追加）
    StealthKill,
    // ボス（あとから追加）
    BossShot,
    // 金の魚を倒したとき（あとから追加。音がなければふつうの倒した音になる）
    GoldFishKilled,
}

// 音量を変えられる場所。AudioMixer のグループ名と同じ名前にしてある。
public enum VolumeGroup
{
    Master,
    BGM,
    SE,
}
