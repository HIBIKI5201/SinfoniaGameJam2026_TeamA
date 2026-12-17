using System.Collections.Generic;
using UnityEngine;

// ボス戦中に雑魚敵を出す
// 画面の右の外から、ボスの体と重ならない上下の帯に出す。怒りレベルが高いほど、短い間隔でたくさん出す
// ボスの Prefab の一番上に付ける。ボスが倒れたら、出した雑魚は全部消す
[RequireComponent(typeof(BossHealth))]
public class BossMinionSpawner : MonoBehaviour
{
    [Header("出す敵")]
    [Tooltip("出す雑魚敵の Prefab。複数入れると、毎回ランダムに 1 つ選ぶ。本物の敵ができるまでは TestScrollEnemy を入れておく")]
    [SerializeField] private GameObject[] _minionPrefabs = new GameObject[0];

    [Header("タイミング")]
    [Tooltip("ボスが止まってから、最初の雑魚を出すまでの秒数")]
    [SerializeField] private float _firstDelay = 4f;

    [Tooltip("雑魚を出す間隔（秒）。左から怒りレベル 1〜5 の値。足りないときは最後の値を使う")]
    [SerializeField] private float[] _intervalByLevel = { 6f, 5f, 4f, 3.5f, 3f };

    [Tooltip("同時にいられる雑魚の数。左から怒りレベル 1〜5 の値。これ以上いるときは出さない")]
    [SerializeField] private int[] _maxAliveByLevel = { 2, 2, 3, 3, 4 };

    [Header("出す場所")]
    [Tooltip("画面の右端から、どれだけ外（右）に出すか（マス）")]
    [SerializeField] private float _spawnMarginX = 1f;

    [Tooltip("画面の上端・下端から、どれだけ内側に出すか（マス）")]
    [SerializeField] private float _screenMarginY = 0.8f;

    [Tooltip("ボスの中心から上下にこの距離までは出さない（ボスの体と重ならないように。マス）")]
    [SerializeField] private float _avoidBossHalfHeight = 3.2f;

    [Tooltip("雑魚を左へ流す速さ（1 秒に何マス）。ボス戦はスクロールが止まるので、その代わり。道中のスクロールと同じ 2 にすると道中と同じ見え方になる")]
    [SerializeField] private float _minionDriftSpeed = 2f;

    private BossHealth _health;
    private BossEntrance _entrance;
    private Camera _camera;

    // 出した雑魚（倒されたり画面の外で消えたりすると null になる）
    private readonly List<GameObject> _minions = new List<GameObject>();

    // 今の怒りレベル（1〜5）
    private int _angerLevel = 1;

    // 次の雑魚を出すまでの秒数
    private float _timer;

    // 止まる位置に着いたあと、最初の待ち時間を入れたか
    private bool _hasStarted;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _health = GetComponent<BossHealth>();
        _entrance = GetComponent<BossEntrance>();
        _camera = Camera.main;
    }

    /// <summary>
    /// 怒りレベルと、ボスが倒れたことを受け取れるようにする。
    /// </summary>
    private void OnEnable()
    {
        GameEvents.OnBossAngerChanged += SetAngerLevel;
        if (_health != null) _health.Defeated += ClearMinions;
    }

    /// <summary>
    /// 受け取るのをやめる。
    /// </summary>
    private void OnDisable()
    {
        GameEvents.OnBossAngerChanged -= SetAngerLevel;
        if (_health != null) _health.Defeated -= ClearMinions;
    }

    /// <summary>
    /// ボスが止まったら、間隔ごとに雑魚を出す。
    /// </summary>
    private void Update()
    {
        if (_health.IsDefeated) return;
        if (_entrance != null && !_entrance.HasArrived) return;

        if (!_hasStarted)
        {
            _hasStarted = true;
            _timer = _firstDelay;
        }

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        _timer = ValueForLevel(_intervalByLevel, 5f);

        _minions.RemoveAll(m => m == null);
        if (_minions.Count >= ValueForLevel(_maxAliveByLevel, 3)) return;

        Spawn();
    }

    /// <summary>
    /// 雑魚を 1 体、画面の右の外に出す。
    /// </summary>
    [ContextMenu("雑魚を 1 体出す")]
    private void Spawn()
    {
        if (_minionPrefabs.Length == 0 || _camera == null) return;

        GameObject prefab = _minionPrefabs[Random.Range(0, _minionPrefabs.Length)];
        if (prefab == null) return;

        Vector3 center = _camera.transform.position;
        float halfWidth = _camera.orthographicSize * _camera.aspect;
        float x = center.x + halfWidth + _spawnMarginX;
        float y = PickSpawnY(center.y, _camera.orthographicSize);

        GameObject minion = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity);
        _minions.Add(minion);

        // スクロールが止まっていても、道中と同じように左へ流れてくるようにする
        if (_minionDriftSpeed > 0f)
        {
            BossMinionDrift drift = minion.AddComponent<BossMinionDrift>();
            drift.Speed = _minionDriftSpeed;
        }
    }

    /// <summary>
    /// ボスの体を避けて、上か下の帯から高さを選ぶ。帯がないときは画面の中からそのまま選ぶ。
    /// </summary>
    private float PickSpawnY(float centerY, float halfHeight)
    {
        float top = centerY + halfHeight - _screenMarginY;
        float bottom = centerY - halfHeight + _screenMarginY;
        float bossY = transform.position.y;

        // 上の帯と下の帯（ボスの体より外側）
        float upperMin = Mathf.Max(bossY + _avoidBossHalfHeight, bottom);
        float lowerMax = Mathf.Min(bossY - _avoidBossHalfHeight, top);
        bool hasUpper = upperMin <= top;
        bool hasLower = lowerMax >= bottom;

        if (hasUpper && hasLower)
        {
            return Random.value < 0.5f ? Random.Range(upperMin, top) : Random.Range(bottom, lowerMax);
        }
        if (hasUpper) return Random.Range(upperMin, top);
        if (hasLower) return Random.Range(bottom, lowerMax);
        return Random.Range(bottom, top);
    }

    /// <summary>
    /// 今の怒りレベルに合う値を表から取り出す。表が空なら代わりの値を返す。
    /// </summary>
    private T ValueForLevel<T>(T[] table, T fallback)
    {
        if (table == null || table.Length == 0) return fallback;
        int index = Mathf.Clamp(_angerLevel - 1, 0, table.Length - 1);
        return table[index];
    }

    /// <summary>
    /// 怒りレベルが変わったら覚えておく。
    /// </summary>
    private void SetAngerLevel(int level)
    {
        _angerLevel = Mathf.Clamp(level, 1, 5);
    }

    /// <summary>
    /// 出した雑魚を全部消す（ボスが倒れたとき）。倒したことにはしない。
    /// </summary>
    private void ClearMinions()
    {
        foreach (GameObject minion in _minions)
        {
            if (minion != null) Destroy(minion);
        }
        _minions.Clear();
    }

    /// <summary>
    /// 雑魚が出てくる帯をシーンビューに表示する（ボスを選んだとき）。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.5f);
        Vector3 p = transform.position;
        Gizmos.DrawLine(p + new Vector3(-10f, _avoidBossHalfHeight), p + new Vector3(10f, _avoidBossHalfHeight));
        Gizmos.DrawLine(p + new Vector3(-10f, -_avoidBossHalfHeight), p + new Vector3(10f, -_avoidBossHalfHeight));
    }
}
