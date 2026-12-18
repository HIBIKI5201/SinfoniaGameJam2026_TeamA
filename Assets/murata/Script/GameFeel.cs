using System.Collections;
using UnityEngine;

// 爽快感の演出をまとめたもの
// ・倒したときに光の粒が弾ける（Burst）
// ・弾が当たったところが一瞬光る（HitSpark）
// ・画面が揺れる（Shake）
// ・倒した瞬間に一瞬だけ時間がほぼ止まる（HitStop）
// どこにも置かなくてよい。最初に呼ばれたときに、自分で見えないオブジェクトを作って動く
// 敵が倒れたこと（EnemyTakeDamage.Defeated）は自分で受け取り、弾ける・止まる・コンボなら揺れる、を行う
[DefaultExecutionOrder(-2000)]
public class GameFeel : MonoBehaviour
{
    // ---- 倒したときの光の粒 ----
    // 粒の数
    private const int BurstCount = 14;
    // 粒の大きさ
    private const float BurstSize = 0.14f;
    // 粒が飛ぶ速さ（最小・最大）
    private const float BurstSpeedMin = 2f;
    private const float BurstSpeedMax = 5f;
    // 粒が消えるまでの秒数
    private const float BurstSeconds = 0.45f;

    // ---- 当たったところの光 ----
    // 光の大きさ（広がりきったとき）
    private const float SparkSize = 0.7f;
    // 光が消えるまでの秒数
    private const float SparkSeconds = 0.12f;

    // ---- 倒したときの一瞬の停止 ----
    // ふつうの敵を倒したときに止める秒数（実時間）
    private const float KillHitStopSeconds = 0.05f;
    // 止めているあいだの時間の速さ（0 にすると一時停止と区別できないので、ほぼ 0 にする）
    private const float HitStopTimeScale = 0.02f;

    // ---- コンボのときの揺れ ----
    // この秒数以内に続けて倒したらコンボとみなす（髙梨くんの ScoreManager と同じ 3 秒）
    private const float ComboWindowSeconds = 3f;
    // コンボで倒したときの揺れの強さと長さ
    private const float ComboShakeAmplitude = 0.08f;
    private const float ComboShakeSeconds = 0.15f;

    // 描く Sorting Layer と順番
    private const string SortingLayerName = "Effect";
    private const int SortingOrder = 25;

    // 倒した敵の種類ごとの粒の色
    private static readonly Color SkeletonBurstColor = new Color(0.8f, 0.95f, 1f, 1f);
    private static readonly Color AnglerBurstColor = new Color(1f, 0.85f, 0.4f, 1f);
    // 金色のボーナス魚を倒したときの光の粒の色
    private static readonly Color GoldBurstColor = new Color(1f, 0.78f, 0.1f, 1f);
    // ステルスキル（気づかれる前に倒した）ときの粒の色
    private static readonly Color StealthBurstColor = new Color(1f, 0.95f, 0.3f, 1f);

    private static GameFeel _instance;

    // 粒と光に使う、ふちがぼけた白い丸
    private Sprite _softCircle;
    private Material _material;

    // 揺れ
    private Camera _shakeCamera;
    private Vector3 _appliedShakeOffset;
    private float _shakeAmplitude;
    private float _shakeTimeLeft;
    private float _shakeDuration;

    // 一瞬の停止
    private Coroutine _hitStopRoutine;

    // 最後に敵を倒した時刻（コンボを数えるため）
    private float _lastKillTime = -100f;

    /// <summary>
    /// ゲームが始まったら、見えない演出係を 1 つ作っておく。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateOnStart()
    {
        EnsureInstance();
    }

    /// <summary>
    /// 演出係がなければ作る。シーンが変わっても残す。
    /// </summary>
    private static GameFeel EnsureInstance()
    {
        if (_instance != null) return _instance;

        GameObject feelObject = new GameObject("GameFeel");
        DontDestroyOnLoad(feelObject);
        _instance = feelObject.AddComponent<GameFeel>();
        return _instance;
    }

    /// <summary>
    /// 粒と光に使う丸い絵と材質を作り、敵が倒れた知らせを受け取り始める。
    /// </summary>
    private void Awake()
    {
        _softCircle = CreateSoftCircle(32);
        _material = new Material(Shader.Find("Sprites/Default"));
        EnemyTakeDamage.Defeated += OnEnemyDefeated;
    }

    /// <summary>
    /// 知らせを止めて、作った絵と材質を片づける。
    /// </summary>
    private void OnDestroy()
    {
        EnemyTakeDamage.Defeated -= OnEnemyDefeated;
        if (_instance == this) _instance = null;
        if (_material != null) Destroy(_material);
        if (_softCircle != null)
        {
            Destroy(_softCircle.texture);
            Destroy(_softCircle);
        }
    }

    /// <summary>
    /// ライトに関係なく光って見える、ふちがぼけた白い丸の絵（ボスの目の光などに使う）。
    /// </summary>
    public static Sprite SoftCircle => EnsureInstance()._softCircle;

    /// <summary>
    /// ライトに関係なく光って見える材質（Sprites/Default）。
    /// </summary>
    public static Material GlowMaterial => EnsureInstance()._material;

    /// <summary>
    /// 倒したときの光の粒を出す。
    /// </summary>
    public static void Burst(Vector3 position, Color color)
    {
        GameFeel feel = EnsureInstance();
        for (int i = 0; i < BurstCount; i++)
        {
            float angle = (i + Random.value * 0.6f) / BurstCount * Mathf.PI * 2f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float speed = Random.Range(BurstSpeedMin, BurstSpeedMax);
            float size = BurstSize * Random.Range(0.7f, 1.3f);
            feel.StartCoroutine(feel.MoveParticle(position, direction * speed, size, color, BurstSeconds));
        }
    }

    /// <summary>
    /// 弾が当たったところを一瞬光らせる。
    /// </summary>
    public static void HitSpark(Vector3 position)
    {
        GameFeel feel = EnsureInstance();
        feel.StartCoroutine(feel.Spark(position));
    }

    /// <summary>
    /// 画面を揺らす。揺れている途中なら、強いほうを残す。
    /// </summary>
    public static void Shake(float amplitude, float seconds)
    {
        GameFeel feel = EnsureInstance();
        if (amplitude < feel._shakeAmplitude * (feel._shakeTimeLeft / Mathf.Max(feel._shakeDuration, 0.0001f)))
        {
            return;
        }
        feel._shakeAmplitude = amplitude;
        feel._shakeDuration = seconds;
        feel._shakeTimeLeft = seconds;
    }

    /// <summary>
    /// 一瞬だけ時間をほぼ止める（実時間で指定した秒数）。
    /// </summary>
    public static void HitStop(float seconds)
    {
        GameFeel feel = EnsureInstance();
        // ポーズ中・リザルト待ちなど、ほかが時間を止めているときは何もしない
        if (Time.timeScale != 1f && feel._hitStopRoutine == null) return;

        if (feel._hitStopRoutine != null) feel.StopCoroutine(feel._hitStopRoutine);
        feel._hitStopRoutine = feel.StartCoroutine(feel.HitStopRoutine(seconds));
    }

    /// <summary>
    /// 敵が倒れたら、光の粒を出し、一瞬止め、続けて倒していれば画面を揺らす。
    /// </summary>
    private void OnEnemyDefeated(EnemyTakeDamage enemy, bool isStealth)
    {
        if (enemy == null) return;

        Color color = enemy.Type == EnemyType.GoldFish
            ? GoldBurstColor
            : isStealth
                ? StealthBurstColor
                : (enemy.Type == EnemyType.Anglerfish ? AnglerBurstColor : SkeletonBurstColor);
        Burst(enemy.transform.position, color);
        HitStop(KillHitStopSeconds);

        // 前に倒してから 3 秒以内ならコンボ
        if (Time.time - _lastKillTime <= ComboWindowSeconds)
        {
            Shake(ComboShakeAmplitude, ComboShakeSeconds);
        }
        _lastKillTime = Time.time;
    }

    /// <summary>
    /// フレームの最初に、前のフレームで足した揺れを戻す（カメラのスクロールを狂わせないため）。
    /// </summary>
    private void Update()
    {
        RemoveShakeOffset();
    }

    /// <summary>
    /// フレームの最後に、今のフレームの揺れを足す。
    /// </summary>
    private void LateUpdate()
    {
        if (_shakeTimeLeft <= 0f) return;

        _shakeCamera = Camera.main;
        if (_shakeCamera == null) return;

        // 時間が止まっていても揺れるように、実時間で減らす
        _shakeTimeLeft -= Time.unscaledDeltaTime;
        float strength = _shakeAmplitude * Mathf.Clamp01(_shakeTimeLeft / Mathf.Max(_shakeDuration, 0.0001f));
        _appliedShakeOffset = (Vector3)(Random.insideUnitCircle * strength);
        _shakeCamera.transform.position += _appliedShakeOffset;
    }

    /// <summary>
    /// 足していた揺れをカメラから戻す。
    /// </summary>
    private void RemoveShakeOffset()
    {
        if (_shakeCamera != null && _appliedShakeOffset != Vector3.zero)
        {
            _shakeCamera.transform.position -= _appliedShakeOffset;
        }
        _appliedShakeOffset = Vector3.zero;
    }

    /// <summary>
    /// 時間をほぼ止めて、実時間で待ってから戻す。待つあいだにほかが時間を変えたら、そちらに任せる。
    /// </summary>
    private IEnumerator HitStopRoutine(float seconds)
    {
        Time.timeScale = HitStopTimeScale;
        yield return new WaitForSecondsRealtime(seconds);
        if (Mathf.Approximately(Time.timeScale, HitStopTimeScale))
        {
            Time.timeScale = 1f;
        }
        _hitStopRoutine = null;
    }

    /// <summary>
    /// 光の粒を 1 つ飛ばして、だんだん遅く・小さく・薄くして消す。
    /// </summary>
    private IEnumerator MoveParticle(Vector3 start, Vector2 velocity, float size, Color color, float seconds)
    {
        SpriteRenderer particle = CreateDot("BurstDot", start, size, color);
        float elapsed = 0f;
        Vector3 position = start;
        while (elapsed < seconds && particle != null)
        {
            // 一瞬止まっているあいだも少し動くように、実時間で進める
            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            float progress = elapsed / seconds;

            position += (Vector3)(velocity * (1f - progress) * delta);
            particle.transform.position = position;
            particle.transform.localScale = Vector3.one * size * (1f - progress * 0.6f);

            Color current = color;
            current.a = color.a * (1f - progress);
            particle.color = current;
            yield return null;
        }
        if (particle != null) Destroy(particle.gameObject);
    }

    /// <summary>
    /// 当たったところに白い光を出し、ぱっと広げて消す。
    /// </summary>
    private IEnumerator Spark(Vector3 position)
    {
        SpriteRenderer spark = CreateDot("HitSpark", position, 0.1f, Color.white);
        float elapsed = 0f;
        while (elapsed < SparkSeconds && spark != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = elapsed / SparkSeconds;
            spark.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, SparkSize, progress);
            spark.color = new Color(1f, 1f, 1f, 1f - progress);
            yield return null;
        }
        if (spark != null) Destroy(spark.gameObject);
    }

    /// <summary>
    /// ライトに関係なく光る丸を 1 つ作る。
    /// </summary>
    private SpriteRenderer CreateDot(string name, Vector3 position, float size, Color color)
    {
        GameObject dotObject = new GameObject(name);
        dotObject.transform.position = position;
        dotObject.transform.localScale = Vector3.one * size;

        SpriteRenderer dot = dotObject.AddComponent<SpriteRenderer>();
        dot.sprite = _softCircle;
        dot.sharedMaterial = _material;
        dot.color = color;
        dot.sortingLayerID = SortingLayer.NameToID(SortingLayerName);
        dot.sortingOrder = SortingOrder;
        return dot;
    }

    /// <summary>
    /// ふちがぼけた白い丸の絵を、その場で作る（借りた絵を使わずに済ませるため）。
    /// </summary>
    private static Sprite CreateSoftCircle(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha *= alpha;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        // 1 マス（1 unit）の大きさになるようにする
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
