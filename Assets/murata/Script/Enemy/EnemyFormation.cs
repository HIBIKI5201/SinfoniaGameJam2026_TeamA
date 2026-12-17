using UnityEngine;

// 敵を隊列（横一列・縦の壁・斜め・V 字）に並べて出す
// 画面の右端がこの位置に近づいたら、決めた形に敵を並べて出し、自分は消える
// 暗闇では白い目だけが見えるので、目が列になって迫ってくる
// ステージの敵の Prefab（Stage1_Enemies）の子に置く。Scene ビューでは、出る位置に白い丸が描かれる
public class EnemyFormation : MonoBehaviour
{
    // 並べ方
    public enum Shape
    {
        // 横一列。この位置から右へ並ぶ（先頭から順に来る）
        Row,
        // 縦一列（壁）。この位置を真ん中に上下へ並ぶ。Gap Index で 1 か所抜け道を作れる
        Column,
        // 斜め。この位置から Diagonal Step ずつずらして並ぶ
        Diagonal,
        // V 字。この位置を先頭に、右上と右下へ開いて並ぶ
        VShape,
    }

    [Tooltip("出す敵の Prefab（ふつうは SkeletonFish）")]
    [SerializeField] private GameObject _enemyPrefab;

    [Tooltip("並べ方。Row：横一列 / Column：縦の壁 / Diagonal：斜め / VShape：V 字")]
    [SerializeField] private Shape _shape = Shape.Row;

    [Tooltip("並べる数")]
    [SerializeField] private int _count = 5;

    [Tooltip("となりの敵との間（マス）。横一列なら横の間、縦の壁なら縦の間、V 字なら斜めの間")]
    [SerializeField] private float _spacing = 1.2f;

    [Tooltip("斜めのときの、1 匹ごとのずれ（横・縦、マス）")]
    [SerializeField] private Vector2 _diagonalStep = new Vector2(0.8f, 0.9f);

    [Tooltip("縦の壁のとき、抜けさせる番号（下から 0, 1, 2...）。-1 なら抜け道なし")]
    [SerializeField] private int _gapIndex = -1;

    [Tooltip("上下の波打ちを 1 匹ごとにずらす量（0〜1 で 1 往復分）。0 なら全員そろって揺れ、0.1 くらいなら蛇のようにうねる")]
    [SerializeField] private float _wavePhaseStep = 0.1f;

    [Tooltip("画面の右端が、この位置よりどれだけ手前（左）に来たら出すか（マス）")]
    [SerializeField] private float _spawnMargin = 1f;

    private Camera _camera;

    /// <summary>
    /// カメラを探す。
    /// </summary>
    private void Start()
    {
        _camera = Camera.main;
    }

    /// <summary>
    /// 画面の右端が近づいたら、敵を並べて出す。
    /// </summary>
    private void Update()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
            if (_camera == null) return;
        }

        float rightEdge = _camera.transform.position.x + _camera.orthographicSize * _camera.aspect;
        if (rightEdge + _spawnMargin < transform.position.x) return;

        Spawn();
        Destroy(gameObject);
    }

    /// <summary>
    /// 決めた形に、敵を並べて出す。
    /// </summary>
    private void Spawn()
    {
        if (_enemyPrefab == null)
        {
            Debug.LogWarning($"{name} の EnemyFormation：Enemy Prefab を入れてください", this);
            return;
        }

        for (int i = 0; i < _count; i++)
        {
            if (_shape == Shape.Column && i == _gapIndex) continue;

            Vector3 position = transform.position + (Vector3)Offset(i);
            GameObject enemy = Instantiate(_enemyPrefab, position, Quaternion.identity);

            SkeletonSwim swim = enemy.GetComponent<SkeletonSwim>();
            if (swim != null) swim.SetWavePhase(Mathf.Repeat(i * _wavePhaseStep, 1f));
        }
    }

    /// <summary>
    /// i 番目の敵の、この位置からのずれ。
    /// </summary>
    private Vector2 Offset(int i)
    {
        switch (_shape)
        {
            case Shape.Column:
                return new Vector2(0f, (i - (_count - 1) * 0.5f) * _spacing);
            case Shape.Diagonal:
                return _diagonalStep * i;
            case Shape.VShape:
                // 0 番が先頭。1, 2 番が 1 段目の上下、3, 4 番が 2 段目の上下…
                int rank = (i + 1) / 2;
                float side = i % 2 == 1 ? 1f : -1f;
                return new Vector2(rank * _spacing * 0.8f, side * rank * _spacing * 0.7f);
            default:
                return new Vector2(i * _spacing, 0f);
        }
    }

    /// <summary>
    /// Scene ビューに、敵が出る位置を白い丸で描く（配置を見やすくするため）。
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.8f);
        for (int i = 0; i < _count; i++)
        {
            if (_shape == Shape.Column && i == _gapIndex) continue;
            Gizmos.DrawWireSphere(transform.position + (Vector3)Offset(i), 0.3f);
        }
    }
}
