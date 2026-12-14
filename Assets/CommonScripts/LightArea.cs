using UnityEngine;

// 光が届く範囲。光を出すもの（自機・弾・提灯・サーチライト）に付ける。
// 付ける人：自機・弾（Aさん）、提灯・サーチライト（Bさん）。
// 読む人：敵・ボス（Bさん）。OnTriggerEnter2D などで LightArea を見つけたら Kind を見て反応する。
// 範囲は同じ GameObject の Collider2D（Is Trigger をオン）で決める。
[RequireComponent(typeof(Collider2D))]
public class LightArea : MonoBehaviour
{
    [SerializeField] private LightKind _kind;

    // この光の種類
    public LightKind Kind => _kind;

    private void Awake()
    {
        // 光の範囲はぶつかる壁ではなく「入ったかどうか」を調べる場所なので、トリガーにしておく必要がある
        Collider2D area = GetComponent<Collider2D>();
        if (!area.isTrigger)
        {
            Debug.LogError($"{name} の LightArea：Collider2D の Is Trigger をオンにしてください", this);
        }
    }
}
