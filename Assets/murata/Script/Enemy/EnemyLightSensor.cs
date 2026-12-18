using System.Collections.Generic;
using UnityEngine;

// 敵が自機の光・弾の光に入っているかを調べて、気づき具合（EnemyAwearness）に伝える
// 自機の光に入っている間は「？」のゲージがたまる。弾の光に入ったら、すぐ「？」にしてゲージをたまり始めさせる
// 敵の Prefab の一番上（体の当たり判定がある所）に付ける。光は LightArea の種類（Kind）で見分ける
// 提灯など子どもに付いている当たり判定は見ない（体の当たり判定だけで調べる）
[RequireComponent(typeof(EnemyAwearness))]
public class EnemyLightSensor : MonoBehaviour
{
    [Tooltip("光に入ったかを調べる体の当たり判定。空なら、この GameObject の Collider2D を使う")]
    [SerializeField] private Collider2D _body;

    [Tooltip("弾の光に入ったとき、すぐ足すゲージの量（ゲージは 100 で満タン）")]
    [SerializeField] private float _bulletNoticeAmount = 10f;

    // 今、自機の光か弾の光に入っているか（金色の魚の見え方などで使う）
    public bool IsInPlayerLight { get; private set; }

    private EnemyAwearness _awareness;

    // 体に重なっている当たり判定（毎回作らないように使い回す）
    private readonly List<Collider2D> _overlaps = new List<Collider2D>();

    // 前の回に重なっていた弾の光（新しく入った弾の光だけ数えるため）
    private readonly HashSet<LightArea> _bulletLights = new HashSet<LightArea>();
    private readonly HashSet<LightArea> _bulletLightsNow = new HashSet<LightArea>();

    // 重なりを調べる条件（トリガーも含める）
    private ContactFilter2D _filter;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
        if (_body == null) _body = GetComponent<Collider2D>();

        // レイヤーで絞らず、トリガー（光の範囲）も含めて全部調べる
        _filter = new ContactFilter2D { useTriggers = true };

        if (_body == null)
        {
            Debug.LogError($"{name} の EnemyLightSensor：体の Collider2D が見つかりません", this);
        }
    }

    /// <summary>
    /// 体に重なっている光を調べて、気づき具合に伝える。
    /// </summary>
    private void FixedUpdate()
    {
        if (_body == null || !_body.enabled) return;

        bool inPlayerLight = false;
        _bulletLightsNow.Clear();

        _overlaps.Clear();
        _body.Overlap(_filter, _overlaps);
        foreach (Collider2D other in _overlaps)
        {
            if (other == null || !other.enabled) continue;

            LightArea area = other.GetComponent<LightArea>();
            if (area == null) continue;

            if (area.Kind == LightKind.PlayerLight)
            {
                inPlayerLight = true;
            }
            else if (area.Kind == LightKind.BulletLight)
            {
                inPlayerLight = true;
                _bulletLightsNow.Add(area);

                // 新しく入ってきた弾の光なら、すぐ「？」にする
                if (!_bulletLights.Contains(area))
                {
                    _awareness.Notice(_bulletNoticeAmount);
                }
            }
        }

        _bulletLights.Clear();
        _bulletLights.UnionWith(_bulletLightsNow);

        IsInPlayerLight = inPlayerLight;
        _awareness.SetPlayerInSight(inPlayerLight);
    }

    /// <summary>
    /// 止まったら、光から出たことにする。
    /// </summary>
    private void OnDisable()
    {
        IsInPlayerLight = false;
        if (_awareness != null) _awareness.SetPlayerInSight(false);
        _bulletLights.Clear();
    }
}
