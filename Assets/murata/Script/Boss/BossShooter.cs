using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// ボスが光る弾を撃つ。撃ち方（自機を狙う連射 / 扇形 / 円形）を順番にくり返す
// 怒りレベル（1〜5）が高いほど、1 回に撃つ弾の数が増える
// ボスの Prefab の一番上に付ける。登場が終わってから撃ち始め、倒れたら止まって弾も消える
// 再生中にインスペクターで数値を変えると、次に撃つときから効く
public class BossShooter : MonoBehaviour
{
    // 撃ち方
    public enum ShotPattern
    {
        // 自機を狙って、少しずつ間をあけて連射する
        Aimed,
        // 自機の方へ、扇形に広げて撃つ
        Fan,
        // 全方向に円形にばらまく
        Ring,
    }

    [Header("弾")]
    [SerializeField, Tooltip("撃つ弾の Prefab（BossBullet が付いたもの）")] private BossBullet _bulletPrefab;

    [SerializeField, Tooltip("弾が出る場所。ボスの真ん中からのずれ（ワールドの長さ）。ボスは左向きなので、口のあたりは x がマイナス")] private Vector2 _muzzleOffset = new Vector2(-2.5f, -0.3f);

    [SerializeField, Tooltip("弾の速さ（ワールドの長さ / 秒）")] private float _bulletSpeed = 5f;

    [Header("タイミング")]
    [SerializeField, Tooltip("登場が終わってから、最初に撃つまでの秒数")] private float _firstDelay = 1f;

    [SerializeField, Tooltip("撃ち方 1 回ごとの間の秒数")] private float _patternInterval = 2f;

    [SerializeField, Tooltip("撃ち方の順番。上から順にくり返す")] private ShotPattern[] _patterns = { ShotPattern.Aimed, ShotPattern.Fan, ShotPattern.Ring };

    [Header("怒りレベル")]
    [SerializeField, Range(1, 5), Tooltip("今の怒りレベル。GameEvents の怒りレベルが変わると自動で変わる。試すときは再生中にここを動かす")] private int _angerLevel = 1;

    [Header("自機を狙う連射（Aimed）")]
    [SerializeField, Tooltip("怒りレベル 1 のときの連射の数")] private int _aimedCount = 3;

    [SerializeField, Tooltip("怒りレベルが 1 上がるごとに増える数")] private int _aimedCountPerLevel = 1;

    [SerializeField, Tooltip("連射の 1 発ごとの間の秒数")] private float _aimedBurstInterval = 0.15f;

    [Header("扇形（Fan）")]
    [SerializeField, Tooltip("怒りレベル 1 のときの弾の数")] private int _fanCount = 3;

    [SerializeField, Tooltip("怒りレベルが 1 上がるごとに増える数")] private int _fanCountPerLevel = 1;

    [SerializeField, Tooltip("扇の広さ（度）。両端の弾の間の角度")] private float _fanAngle = 50f;

    [Header("円形（Ring）")]
    [SerializeField, Tooltip("怒りレベル 1 のときの弾の数")] private int _ringCount = 8;

    [SerializeField, Tooltip("怒りレベルが 1 上がるごとに増える数")] private int _ringCountPerLevel = 3;

    [SerializeField, Tooltip("撃つたびに円をずらす角度（度）。同じ所に隙間ができ続けないようにする")] private float _ringRotateStep = 11f;

    [Header("怒りレベルで増える攻撃")]
    [SerializeField, Tooltip("怒りレベルが 1 上がるごとに、撃ち方の間の秒数を何割へらすか（0.12 なら レベル5 で 約半分）"), Range(0f, 0.2f)] private float _intervalShrinkPerLevel = 0.12f;

    [SerializeField, Tooltip("怒りレベルが 1 上がるごとに、弾が何割速くなるか"), Range(0f, 0.2f)] private float _speedUpPerLevel = 0.07f;

    [SerializeField, Tooltip("このレベルから、扇形と円形を 2 回続けて撃つ（2 回目は少しずらす）"), Range(1, 6)] private int _doubleWaveLevel = 3;

    [SerializeField, Tooltip("このレベルから、扇形と円形のあとに自機を狙う弾も撃つ"), Range(1, 6)] private int _chaserLevel = 4;

    [SerializeField, Tooltip("このレベルから、撃ち方のあとに渦巻きの弾を撒く"), Range(1, 6)] private int _spiralLevel = 5;

    [SerializeField, Tooltip("渦巻きの弾の数")] private int _spiralCount = 16;

    [SerializeField, Tooltip("渦巻きの 1 発ごとの間の秒数")] private float _spiralInterval = 0.06f;

    // 登場中は撃たないようにするため
    private BossEntrance _entrance;

    // 倒れたら撃たないようにするため
    private BossHealth _health;

    // 狙う相手（自機）
    private Transform _player;

    // 弾のプール（使い終わった弾を消さずに取っておき、次に使い回す）
    private ObjectPool<BossBullet> _pool;

    // 今飛んでいる弾（ボスが倒れたらまとめて消す）
    private readonly HashSet<BossBullet> _activeBullets = new HashSet<BossBullet>();

    // 次に撃つまでの秒数
    private float _timer;

    // 次に使う撃ち方の番号
    private int _patternIndex;

    // 円形を撃つたびにずらしていく角度
    private float _ringRotation;

    // 登場が終わって撃ち始めたか
    private bool _started;

    // 今の怒りレベル（1〜5）
    public int AngerLevel => _angerLevel;

    private void Awake()
    {
        _entrance = GetComponent<BossEntrance>();
        _health = GetComponent<BossHealth>();

        _pool = new ObjectPool<BossBullet>(
            CreateBullet,
            bullet => bullet.gameObject.SetActive(true),
            bullet => bullet.gameObject.SetActive(false),
            bullet =>
            {
                if (bullet != null) Destroy(bullet.gameObject);
            },
            false, 32, 300);
    }

    private void OnEnable()
    {
        GameEvents.OnBossAngerChanged += SetAngerLevel;
    }

    private void OnDisable()
    {
        GameEvents.OnBossAngerChanged -= SetAngerLevel;
    }

    /// <summary>
    /// ボスが消えるとき、飛んでいる弾とプールの弾を全部消す。
    /// </summary>
    private void OnDestroy()
    {
        foreach (BossBullet bullet in _activeBullets)
        {
            if (bullet != null) Destroy(bullet.gameObject);
        }
        _activeBullets.Clear();
        _pool?.Clear();
    }

    /// <summary>
    /// 登場が終わるのを待ってから、決まった間隔で撃ち方を順番に撃つ。倒れたら弾を消して止まる。
    /// </summary>
    private void Update()
    {
        if (_health != null && _health.IsDefeated)
        {
            ClearBullets();
            return;
        }

        if (_entrance != null && !_entrance.HasArrived) return;

        if (!_started)
        {
            _started = true;
            _timer = _firstDelay;
        }

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        // 怒るほど、次の撃ち方までが短くなる
        _timer = _patternInterval * Mathf.Max(0.3f, 1f - _intervalShrinkPerLevel * (_angerLevel - 1));
        if (_patterns == null || _patterns.Length == 0) return;

        ShotPattern pattern = _patterns[_patternIndex % _patterns.Length];
        _patternIndex++;
        Fire(pattern);
    }

    /// <summary>
    /// 怒りレベルを変える（1〜5 におさめる）。GameEvents の怒りレベルが変わったときにも呼ばれる。
    /// </summary>
    public void SetAngerLevel(int level)
    {
        _angerLevel = Mathf.Clamp(level, 1, 5);
    }

    /// <summary>
    /// 撃ち方を 1 回撃つ。
    /// </summary>
    private void Fire(ShotPattern pattern)
    {
        int levelUp = _angerLevel - 1;
        switch (pattern)
        {
            case ShotPattern.Aimed:
                StartCoroutine(FireAimedBurst(Mathf.Max(1, _aimedCount + _aimedCountPerLevel * levelUp)));
                break;
            case ShotPattern.Fan:
            case ShotPattern.Ring:
                StartCoroutine(FireWaves(pattern, levelUp));
                break;
        }

        // いちばん怒っているときは、渦巻きも撒く
        if (_angerLevel >= _spiralLevel) StartCoroutine(FireSpiral());
    }

    /// <summary>
    /// 扇形か円形を撃つ。怒りレベルが高いと、2 回目をずらして撃ち、自機を狙う弾も足す。
    /// </summary>
    private IEnumerator FireWaves(ShotPattern pattern, int levelUp)
    {
        int waves = _angerLevel >= _doubleWaveLevel ? 2 : 1;
        for (int wave = 0; wave < waves; wave++)
        {
            if (_health != null && _health.IsDefeated) yield break;
            if (pattern == ShotPattern.Fan)
            {
                // 2 回目は弾の間をうめるように、少しずらす
                FireFan(Mathf.Max(1, _fanCount + _fanCountPerLevel * levelUp), wave == 0 ? 0f : _fanAngle / Mathf.Max(2, _fanCount + _fanCountPerLevel * levelUp) * 0.5f);
            }
            else
            {
                FireRing(Mathf.Max(1, _ringCount + _ringCountPerLevel * levelUp));
            }
            yield return new WaitForSeconds(0.35f);
        }

        if (_angerLevel >= _chaserLevel) yield return FireAimedBurst(2);
    }

    /// <summary>
    /// 少しずつ角度を変えながら、渦巻きのように弾を撒く。
    /// </summary>
    private IEnumerator FireSpiral()
    {
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < _spiralCount; i++)
        {
            if (_health != null && _health.IsDefeated) yield break;
            Shoot(start + i * 360f / _spiralCount * 1.5f);
            if (i % 4 == 0) LumenSound.PlaySe(SeType.BossShot, 0.05f);
            yield return new WaitForSeconds(_spiralInterval);
        }
    }

    /// <summary>
    /// 自機を狙って、間をあけて連射する。1 発ごとに狙い直す。
    /// </summary>
    private IEnumerator FireAimedBurst(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_health != null && _health.IsDefeated) yield break;

            Shoot(AngleToPlayer());
            LumenSound.PlaySe(SeType.BossShot, 0.05f);
            yield return new WaitForSeconds(_aimedBurstInterval);
        }
    }

    /// <summary>
    /// 自機の方へ、扇形に広げて撃つ。
    /// </summary>
    private void FireFan(int count, float offset = 0f)
    {
        float center = AngleToPlayer() + offset;
        for (int i = 0; i < count; i++)
        {
            // 1 発なら真ん中、2 発以上なら扇の端から端まで等分する
            float t = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
            Shoot(center + t * _fanAngle);
        }
        LumenSound.PlaySe(SeType.BossShot, 0.05f);
    }

    /// <summary>
    /// 全方向に円形にばらまく。撃つたびに少しずらす。
    /// </summary>
    private void FireRing(int count)
    {
        float step = 360f / count;
        for (int i = 0; i < count; i++)
        {
            Shoot(_ringRotation + i * step);
        }
        _ringRotation += _ringRotateStep;
        LumenSound.PlaySe(SeType.BossShot, 0.05f);
    }

    /// <summary>
    /// 弾を 1 発撃つ。角度は度で、0 が右、90 が上、180 が左。
    /// </summary>
    private void Shoot(float angle)
    {
        if (_bulletPrefab == null) return;

        float rad = angle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

        BossBullet bullet = _pool.Get();
        _activeBullets.Add(bullet);
        float speed = _bulletSpeed * (1f + _speedUpPerLevel * (_angerLevel - 1));
        bullet.Launch(MuzzlePosition, direction * speed, ReleaseBullet);
    }

    /// <summary>
    /// 弾が出る場所から自機への角度（度）。自機が見つからなければ左（180）。
    /// </summary>
    private float AngleToPlayer()
    {
        if (_player == null)
        {
            PlayerLife life = FindAnyObjectByType<PlayerLife>();
            if (life != null) _player = life.transform;
        }
        if (_player == null) return 180f;

        Vector2 toPlayer = (Vector2)_player.position - MuzzlePosition;
        return Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
    }

    // 弾が出る場所（ワールド座標）
    private Vector2 MuzzlePosition => (Vector2)transform.position + _muzzleOffset;

    /// <summary>
    /// プールが新しい弾を作るとき。
    /// </summary>
    private BossBullet CreateBullet()
    {
        BossBullet bullet = Instantiate(_bulletPrefab);
        bullet.gameObject.SetActive(false);
        return bullet;
    }

    /// <summary>
    /// 弾が消えたとき、プールに戻す。
    /// </summary>
    private void ReleaseBullet(BossBullet bullet)
    {
        if (!_activeBullets.Remove(bullet)) return;
        _pool.Release(bullet);
    }

    /// <summary>
    /// 飛んでいる弾を全部消す。
    /// </summary>
    private void ClearBullets()
    {
        if (_activeBullets.Count == 0) return;

        // 消すときに一覧から外れるので、写してから回す
        BossBullet[] bullets = new BossBullet[_activeBullets.Count];
        _activeBullets.CopyTo(bullets);
        foreach (BossBullet bullet in bullets)
        {
            if (bullet != null) bullet.Release();
        }
    }

    /// <summary>
    /// 試すとき用。怒りレベルを 1 上げる（5 で止まる）。
    /// </summary>
    [ContextMenu("怒りレベルを 1 上げる")]
    private void TestAngerUp()
    {
        SetAngerLevel(_angerLevel + 1);
    }

    /// <summary>
    /// 試すとき用。弾が出る場所を Scene ビューに黄色い丸で出す。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(MuzzlePosition, 0.3f);
    }
}
