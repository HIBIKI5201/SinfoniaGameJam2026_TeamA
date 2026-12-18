using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// ステージの敵の並べ方を、遊ぶたびにランダムにする
// 隊列（EnemyFormation）はそのまま残し、それ以外の手で置いた敵を消して、代わりにランダムな種類・位置の敵を置き直す
// 決まった数だけ必ず置く敵（金色の魚など）は、ステージを同じ長さに区切って 1 区間に 1 体ずつ置く
// ステージの敵の Prefab（Stage1_Enemies）の一番上に付ける。このコンポーネントをオフにすると、手で置いた並びのまま遊べる
// 置いた敵は、それぞれに付いている ScrollSpawnGate で、画面の右端に近づくまで止まっている
[DefaultExecutionOrder(-2000)]
public class RandomEnemyLayout : MonoBehaviour
{
    // ランダムに選ぶ敵 1 種類ぶんの設定
    [Serializable]
    private class Entry
    {
        [Tooltip("置く敵の Prefab")]
        public GameObject Prefab;

        [Tooltip("選ばれやすさ。ほかの種類と比べて大きいほど多く出る")]
        [Min(0f)] public float Weight = 1f;

        [Tooltip("この位置（X）より右にだけ出す。強い敵をステージの後半だけに出すとき")]
        public float MinX;

        [Tooltip("1 か所にまとめて出す数の最大。1 ならいつも 1 体。2 以上なら 1〜この数のどれか")]
        [Min(1)] public int MaxGroup = 1;
    }

    // 決まった数だけ必ず置く敵の設定
    [Serializable]
    private class FixedEntry
    {
        [Tooltip("置く敵の Prefab")]
        public GameObject Prefab;

        [Tooltip("置く数")]
        [Min(0)] public int Count = 5;
    }

    [Header("並べる範囲")]
    [Tooltip("敵を置き始める位置（X、この Prefab から見た位置）")]
    [SerializeField] private float _startX = 20f;

    [Tooltip("敵を置き終わる位置（X）。ボス戦が始まる位置より手前にする")]
    [SerializeField] private float _endX = 285f;

    [Tooltip("敵を置く高さの下の端（Y）")]
    [SerializeField] private float _minY = -4f;

    [Tooltip("敵を置く高さの上の端（Y）。上の UI に隠れないように少し低めにする")]
    [SerializeField] private float _maxY = 3f;

    [Header("数と間隔")]
    [Tooltip("ランダムに置く場所の数（まとめて出す敵は 1 か所で数える）")]
    [Min(0)] [SerializeField] private int _slotCount = 85;

    [Tooltip("置く位置を、等間隔からどれだけずらしてよいか（0〜0.5。間隔に対する割合）")]
    [Range(0f, 0.5f)] [SerializeField] private float _jitter = 0.4f;

    [Tooltip("敵どうしをこれより近くに置かない（マス）")]
    [SerializeField] private float _minDistance = 1.6f;

    [Tooltip("隊列の前後これだけ（マス）には、ランダムな敵を置かない")]
    [SerializeField] private float _formationClearance = 6f;

    [Tooltip("まとめて出すときの、となりとの間（横・縦、マス）")]
    [SerializeField] private Vector2 _groupStep = new Vector2(2f, 0.8f);

    [Header("敵の種類")]
    [Tooltip("ランダムに選ぶ敵の種類と、選ばれやすさ")]
    [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

    [Tooltip("決まった数だけ必ず置く敵（金色の魚など）。ステージを数で区切って、1 区間に 1 体ずつ置く")]
    [SerializeField] private FixedEntry[] _fixedEntries = Array.Empty<FixedEntry>();

    [Header("テスト")]
    [Tooltip("0 なら毎回ちがう並び。0 以外にすると、同じ数のときは毎回同じ並びになる（不具合を調べるとき用）")]
    [SerializeField] private int _seed;

    // 置いた敵の位置（近すぎないかを調べるため）
    private readonly List<Vector2> _placed = new List<Vector2>();

    // 隊列の位置（X）
    private readonly List<float> _formationXs = new List<float>();

    // 1 つの場所を選ぶときに、やり直してよい回数
    private const int MaxTries = 8;

    /// <summary>
    /// 手で置いた敵を消して、ランダムに置き直す。子の敵が動き出すより先に行う。
    /// </summary>
    private void Awake()
    {
        if (_seed != 0) Random.InitState(_seed);

        RemoveHandPlacedEnemies();
        PlaceFixedEnemies();
        PlaceRandomEnemies();
    }

    /// <summary>
    /// 子のうち、隊列以外（手で置いた敵）を消す。隊列の位置は覚えておく。
    /// </summary>
    private void RemoveHandPlacedEnemies()
    {
        // 消しながら数えるとずれるので、先に一覧にする
        List<Transform> children = new List<Transform>();
        foreach (Transform child in transform) children.Add(child);

        foreach (Transform child in children)
        {
            if (child.GetComponentInChildren<EnemyFormation>(true) != null)
            {
                _formationXs.Add(child.localPosition.x);
                continue;
            }

            // すぐ消えないので、このフレームで動き出さないように先にオフにする
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    /// <summary>
    /// 決まった数の敵を、ステージを数で区切った区間に 1 体ずつ置く。
    /// </summary>
    private void PlaceFixedEnemies()
    {
        foreach (FixedEntry entry in _fixedEntries)
        {
            if (entry == null || entry.Prefab == null || entry.Count <= 0) continue;

            float section = (_endX - _startX) / entry.Count;
            for (int i = 0; i < entry.Count; i++)
            {
                float from = _startX + section * i;
                if (TryFindPosition(from, from + section, out Vector2 position))
                {
                    Spawn(entry.Prefab, position);
                }
            }
        }
    }

    /// <summary>
    /// ステージをほぼ等間隔に区切り、それぞれの場所に、選ばれやすさに合わせてランダムな敵を置く。
    /// </summary>
    private void PlaceRandomEnemies()
    {
        if (_slotCount <= 0 || _entries.Length == 0) return;

        float step = (_endX - _startX) / _slotCount;
        for (int i = 0; i < _slotCount; i++)
        {
            float center = _startX + step * (i + 0.5f);
            float half = step * _jitter;
            if (!TryFindPosition(center - half, center + half, out Vector2 position)) continue;

            Entry entry = PickEntry(position.x);
            if (entry == null) continue;

            int group = Random.Range(1, entry.MaxGroup + 1);
            for (int n = 0; n < group; n++)
            {
                // 2 体目からは、少し右にずらし、上下は交互にずらす
                float side = n % 2 == 0 ? 1f : -1f;
                Vector2 offset = new Vector2(_groupStep.x * n, _groupStep.y * side * ((n + 1) / 2));
                Vector2 groupPosition = position + offset;
                groupPosition.y = Mathf.Clamp(groupPosition.y, _minY, _maxY);
                Spawn(entry.Prefab, groupPosition);
            }
        }
    }

    /// <summary>
    /// X が from〜to、Y が上下の端の間で、隊列にも、ほかの敵にも近すぎない場所を探す。見つからなければ false。
    /// </summary>
    private bool TryFindPosition(float from, float to, out Vector2 position)
    {
        for (int i = 0; i < MaxTries; i++)
        {
            position = new Vector2(Random.Range(from, to), Random.Range(_minY, _maxY));
            if (IsNearFormation(position.x)) continue;
            if (IsNearPlaced(position)) continue;
            return true;
        }

        position = Vector2.zero;
        return false;
    }

    /// <summary>
    /// 隊列の前後に近いか。
    /// </summary>
    private bool IsNearFormation(float x)
    {
        foreach (float formationX in _formationXs)
        {
            if (Mathf.Abs(x - formationX) < _formationClearance) return true;
        }
        return false;
    }

    /// <summary>
    /// もう置いた敵に近すぎるか。
    /// </summary>
    private bool IsNearPlaced(Vector2 position)
    {
        float minSqr = _minDistance * _minDistance;
        foreach (Vector2 placed in _placed)
        {
            if ((placed - position).sqrMagnitude < minSqr) return true;
        }
        return false;
    }

    /// <summary>
    /// この位置に出せる種類の中から、選ばれやすさに合わせて 1 つ選ぶ。出せる種類がなければ null。
    /// </summary>
    private Entry PickEntry(float x)
    {
        float total = 0f;
        foreach (Entry entry in _entries)
        {
            if (IsUsable(entry, x)) total += entry.Weight;
        }
        if (total <= 0f) return null;

        float pick = Random.value * total;
        foreach (Entry entry in _entries)
        {
            if (!IsUsable(entry, x)) continue;
            pick -= entry.Weight;
            if (pick <= 0f) return entry;
        }

        // 小数の誤差で最後まで来たときは、出せる最後の種類にする
        for (int i = _entries.Length - 1; i >= 0; i--)
        {
            if (IsUsable(_entries[i], x)) return _entries[i];
        }
        return null;
    }

    /// <summary>
    /// この位置で、この種類を選んでよいか。
    /// </summary>
    private static bool IsUsable(Entry entry, float x)
    {
        return entry != null && entry.Prefab != null && entry.Weight > 0f && x >= entry.MinX;
    }

    /// <summary>
    /// 敵をこの Prefab の子として置き、位置を覚えておく。名前に位置を入れて、Hierarchy で見分けやすくする。
    /// </summary>
    private void Spawn(GameObject prefab, Vector2 localPosition)
    {
        GameObject enemy = Instantiate(prefab, transform);
        enemy.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
        enemy.name = $"{prefab.name}_x{Mathf.RoundToInt(localPosition.x)}";
        _placed.Add(localPosition);
    }

    /// <summary>
    /// Scene ビューで選んだとき、敵を置く範囲を四角で描く。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
        Vector3 center = transform.TransformPoint(new Vector3((_startX + _endX) * 0.5f, (_minY + _maxY) * 0.5f, 0f));
        Vector3 size = new Vector3(_endX - _startX, _maxY - _minY, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
