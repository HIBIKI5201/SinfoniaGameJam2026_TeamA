using UnityEngine;
using UnityEngine.Rendering.Universal;

// 光が届く範囲。光を出すもの（自機・弾・提灯・サーチライト）に付ける。
// 付ける人：自機・弾（笹）、提灯・サーチライト（佐野）。
// 読む人：敵・ボス（佐野）。OnTriggerEnter2D などで LightArea を見つけたら Kind を見て反応する。
// 範囲は同じ GameObject の Collider2D（Is Trigger をオン）で決める。
// 同じ GameObject に丸い Light 2D と CircleCollider2D があれば、当たり判定の円を光の大きさ（Radius Outer）に自動で合わせる。
// （光の半径は Scale の影響を受けないが、当たり判定は受けるので、Scale で割って合わせる）
[RequireComponent(typeof(Collider2D))]
public class LightArea : MonoBehaviour
{
    [SerializeField] private LightKind _kind;

    [Tooltip("当たり判定の円を、同じ所の Light 2D の Radius Outer に自動で合わせる（丸い CircleCollider2D のときだけ）")]
    [SerializeField] private bool _matchLightRadius = true;

    // この光の種類
    public LightKind Kind => _kind;

    // 大きさを合わせる光と当たり判定（どちらかがなければ合わせない）
    private Light2D _light;
    private CircleCollider2D _circle;

    private void Awake()
    {
        // 光の範囲はぶつかる壁ではなく「入ったかどうか」を調べる場所なので、トリガーにしておく必要がある
        Collider2D area = GetComponent<Collider2D>();
        if (!area.isTrigger)
        {
            Debug.LogError($"{name} の LightArea：Collider2D の Is Trigger をオンにしてください", this);
        }

        _light = GetComponent<Light2D>();
        _circle = area as CircleCollider2D;
        MatchLightRadius();
    }

    /// <summary>
    /// 光の大きさや Scale が途中で変わっても、毎フレーム当たり判定を合わせる。
    /// </summary>
    private void Update()
    {
        MatchLightRadius();
    }

    /// <summary>
    /// 当たり判定の円の半径を、光の Radius Outer と同じ大きさにする。
    /// </summary>
    private void MatchLightRadius()
    {
        if (!_matchLightRadius || _light == null || _circle == null) return;

        // 丸い光（Point で 360 度）のときだけ。扇形の光は円では表せないので合わせない
        if (_light.lightType != Light2D.LightType.Point || _light.pointLightOuterAngle < 359.9f) return;

        // CircleCollider2D は、Scale の x と y の大きい方で大きさが変わる
        Vector3 scale = transform.lossyScale;
        float s = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        if (s <= 0.0001f) return;

        float radius = _light.pointLightOuterRadius / s;
        if (!Mathf.Approximately(_circle.radius, radius))
        {
            _circle.radius = radius;
        }
    }
}
