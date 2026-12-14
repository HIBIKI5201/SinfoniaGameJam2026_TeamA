using UnityEngine;

// 自機の今の位置を、ほかの機能から読めるようにする置き場所。
// 入れる人：自機（Aさん）。毎フレーム Position に自分の位置を入れる。
// 読む人：敵・ボス（Bさん）。突っ込む方向や狙う位置に使う。
// 自機を作る前は、マウスの位置などを入れて試してよい。
public static class PlayerLocator
{
    // 自機の位置（ワールド座標）
    public static Vector2 Position { get; set; }

    // Play を押すたびにドメインが読み直されない設定なので、前の再生の位置が残らないように 0 に戻す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Position = Vector2.zero;
    }
}
