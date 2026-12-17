using UnityEngine;

// ボス戦の雑魚を、左へ流す
// 道中の敵は、画面のスクロールで左へ流れて見える作りなので、スクロールが止まるボス戦ではほとんど動かない
// そこで、スクロールの代わりに雑魚そのものを左へ動かす。スケルトンが突っ込んでいる間は、突っ込みの向きに任せる
// BossMinionSpawner が雑魚を出すときに自動で付ける。Prefab に付けなくてよい
public class BossMinionDrift : MonoBehaviour
{
    // 左へ流す速さ（1 秒に何マス）。道中のスクロールの速さと同じにすると、道中と同じ見え方になる
    public float Speed { get; set; } = 2f;

    private Rigidbody2D _body;
    private SkeletonSwim _skeleton;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _skeleton = GetComponent<SkeletonSwim>();
    }

    /// <summary>
    /// 物理の 1 回ごとに、少しずつ左へずらす（泳ぎの速さはそのまま、その上に足す）。
    /// </summary>
    private void FixedUpdate()
    {
        if (_skeleton != null && _skeleton.IsRushing) return;

        Vector2 step = Vector2.left * (Speed * Time.fixedDeltaTime);
        if (_body != null && _body.simulated)
        {
            _body.position += step;
        }
        else
        {
            transform.position += (Vector3)step;
        }
    }
}
