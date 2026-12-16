using UnityEngine;

// ボスの提灯の動き方（サーチライト / 周回）と、残りの提灯の数による速さ・点滅を決める
// 仕様：提灯 6〜5 はゆっくり、4〜3 は速くなる、2〜1 は残りの提灯が点滅する
// ボスの Prefab の一番上（BossHealth と同じところ）に付ける
// 毎フレーム全部の提灯に反映するので、再生中にインスペクターで数値を変えてもすぐ効く
// （再生中に変えた値は止めると戻るので、決まったら Prefab にも書き写す）
[RequireComponent(typeof(BossHealth))]
public class BossSearchlightPhase : MonoBehaviour
{
    // 提灯の動き方
    public enum LanternPattern
    {
        // 細長い光を扇のように並べて首振りさせる
        Searchlight,
        // 丸い光の提灯がボスの周りを輪になって回る。輪は広がったり狭まったりする
        Orbit,
    }

    [Header("動き方")]
    // 提灯の動き方。再生中に切り替えてもよい
    [SerializeField, Tooltip("提灯の動き方。Searchlight：細長い光を首振り / Orbit：丸い光の輪がボスの周りを回る。再生中に切り替えてもよい")] private LanternPattern _pattern = LanternPattern.Searchlight;

    [Header("速さ・点滅（どちらの動き方でも使う）")]
    // ゆっくりのときの速さ（倍率）
    [SerializeField, Tooltip("提灯が多いうち（Fast At Or Below より多い）の速さの倍率")] private float _slowSpeed = 1f;

    // 速いときの速さ（倍率）
    [SerializeField, Tooltip("提灯が減ったあと（Fast At Or Below 以下）の速さの倍率")] private float _fastSpeed = 1.8f;

    // 残りの提灯がこの数以下になったら速くする
    [SerializeField, Tooltip("残りの提灯がこの数以下になったら Fast Speed にする")] private int _fastAtOrBelow = 4;

    // 残りの提灯がこの数以下になったら点滅させる
    [SerializeField, Tooltip("残りの提灯がこの数以下になったら点滅させる")] private int _blinkAtOrBelow = 2;

    // 速さのゆらぎ（0 で一定）。0.6 なら 0.4〜1.6 倍の間で速くなったり遅くなったりする
    // 1 より大きくすると、ときどき逆向きに戻るフェイントになる
    [SerializeField, Tooltip("速さのゆらぎ。0 で一定、0.6 なら 0.4〜1.6 倍の間で変わる。1 より大きいとときどき逆向きに戻る")] private float _speedVariation = 0.6f;

    // 速さのゆらぎが変わる速さ（大きいほどせわしなく変わる）
    [SerializeField, Tooltip("ゆらぎが変わる速さ。大きいほど速さがコロコロ変わる")] private float _speedChangeRate = 0.3f;

    [Header("サーチライト")]
    // 光をそろえて動かすか。オンにすると、6 本が扇のように並んで同じタイミングで首を振り、
    // 光と光の間にいつも暗い隙間ができる（プレイヤーは隙間に乗って一緒に動けば避けられる）
    [SerializeField, Tooltip("オン：光を扇のように並べて同じタイミングで首振りさせ、光の間にいつも隙間を作る / オフ：各 Lantern の設定でばらばらに動く")] private bool _alignBeams = true;

    // 扇の真ん中の向き（度）。90 で左（ボスの正面）
    [SerializeField, Tooltip("扇の真ん中の向き（度）。0 で上、90 で左（ボスの正面）、180 で下")] private float _fanCenterAngle = 90f;

    // となりの光との間の角度（度）。光の幅より大きい分が隙間になる
    [SerializeField, Tooltip("となりの光との間の角度（度）。これから Beam Angle を引いた分が隙間になる")] private float _beamSpacing = 30f;

    // 光 1 本の幅（度）
    [SerializeField, Tooltip("光 1 本の幅（度）")] private float _beamAngle = 15f;

    // 光の長さ（ワールドの長さ。画面の高さは 10）
    [SerializeField, Tooltip("光の長さ（ワールドの長さ。画面の高さは 10）。当たり判定も同じ長さになる")] private float _beamLength = 10f;

    // 首振りの幅（真ん中から片側、度）
    [SerializeField, Tooltip("首振りの幅（度）。真ん中から片側にどれだけ振るか")] private float _swingAngle = 30f;

    [Header("周回")]
    // 輪の空き枠の数。提灯 6 つ＋空き 2 つなら、8 等分した輪の 2 枠分が切れ目になる
    [SerializeField, Tooltip("輪の空き枠の数。提灯 6 つ＋空き 2 つなら、8 等分した輪の 2 枠分が切れ目になる")] private int _orbitEmptySlots = 2;

    // 輪が回る速さ（度 / 秒、速さ 1 倍のとき）。マイナスで逆回り
    [SerializeField, Tooltip("輪が回る速さ（度 / 秒）。マイナスで逆回り")] private float _orbitSpeed = 40f;

    // 輪がいちばん狭いときの半径（ワールドの長さ）。ボスの体（横幅およそ 7）より大きくする
    [SerializeField, Tooltip("輪がいちばん狭いときの半径（ワールドの長さ）。ボスの体（横幅およそ 7）が隠れない大きさにする")] private float _orbitRadiusMin = 4.5f;

    // 輪がいちばん広いときの半径
    [SerializeField, Tooltip("輪がいちばん広いときの半径。「これ＋光の半径」が 13 を超えると左端のプレイヤーまで届く")] private float _orbitRadiusMax = 11f;

    // 広がって狭まるまでの秒数
    [SerializeField, Tooltip("輪が広がって狭まるまでの秒数。いちばん狭いところから始まる")] private float _orbitRadiusPeriod = 6f;

    // 輪がいちばん狭いときの、提灯 1 つの丸い光の半径
    [SerializeField, Tooltip("輪がいちばん狭いときの、提灯 1 つの丸い光の半径")] private float _orbitLightRadiusMin = 1.5f;

    // 輪がいちばん広いときの、提灯 1 つの丸い光の半径（輪と一緒に大きくなって、遠くまで届く）
    // 左端まで届かせるには、ボスから画面の左端まで（およそ 13）を「輪の半径 + 光の半径」で超える
    [SerializeField, Tooltip("輪がいちばん広いときの、提灯 1 つの丸い光の半径（輪と一緒に大きくなる）")] private float _orbitLightRadiusMax = 3f;

    // 丸い光のくっきり具合（0〜1）。明るい芯の半径が、光の半径の何割か
    // 1 に近いほどふちがはっきりして、当たり判定の境目が見て分かりやすい
    [SerializeField, Range(0f, 1f), Tooltip("丸い光のくっきり具合。明るい芯が光の半径の何割か。1 に近いほどふちがはっきりして、当たり判定の境目が分かりやすい")] private float _orbitLightSharpness = 0.85f;

    // 輪を画面の中に収めるか。オンにすると、画面の外にはみ出す方向だけ輪がつぶれて楕円になる
    // （画面の外から急に提灯が来ないようにする）
    [SerializeField, Tooltip("オン：画面の外にはみ出す方向だけ輪をつぶして、提灯が画面の中に収まるようにする（外から急に来ない）")] private bool _orbitFitToScreen = true;

    // 提灯を画面の端からどれだけ内側に収めるか（ワールドの長さ）
    [SerializeField, Tooltip("提灯を画面の端からどれだけ内側に収めるか（ワールドの長さ）。大きいほど端に寄らない")] private float _orbitScreenMargin = 1f;

    private BossHealth _health;

    // 提灯ごとのサーチライト（BossHealth の提灯と同じ並び。付いていなければ null）
    private BossSearchlight[] _searchlights;

    // サーチライトのときの提灯の位置（周回から戻すときに使う）
    private Vector3[] _homePositions;

    // 速さのゆらぎ方をボスごとに変えるための値
    private float _speedSeed;

    // 輪の今の向き（度）と、広がり具合の進み（1 で 1 回広がって戻る）
    private float _orbitAngle;
    private float _orbitRadiusPhase;

    private void Awake()
    {
        _health = GetComponent<BossHealth>();
        _speedSeed = Random.Range(0f, 100f);
    }

    /// <summary>
    /// サーチライトと元の位置を集めて、首振りをそろえる。
    /// </summary>
    private void Start()
    {
        int count = _health.Lanterns.Count;
        _searchlights = new BossSearchlight[count];
        _homePositions = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            BossLantern lantern = _health.Lanterns[i];
            if (lantern == null) continue;

            _homePositions[i] = lantern.transform.localPosition;
            _searchlights[i] = lantern.GetComponent<BossSearchlight>();
            if (_alignBeams && _searchlights[i] != null)
            {
                _searchlights[i].ResetPhase();
            }
        }
    }

    /// <summary>
    /// 残りの提灯の数とゆらぎに合わせて速さを決め、動き方に合わせて全部の提灯を動かす。
    /// </summary>
    private void Update()
    {
        if (_searchlights == null) return;

        int litCount = _health.LitLanternCount;
        float baseSpeed = litCount <= _fastAtOrBelow ? _fastSpeed : _slowSpeed;

        // パーリンノイズは 0〜1 なので、-1〜1 にしてからゆらぎの大きさをかける
        float wave = Mathf.PerlinNoise(_speedSeed, Time.time * _speedChangeRate) * 2f - 1f;
        float speed = baseSpeed * (1f + wave * _speedVariation);

        bool blink = litCount > 0 && litCount <= _blinkAtOrBelow;
        for (int i = 0; i < _searchlights.Length; i++)
        {
            BossLantern lantern = _health.Lanterns[i];
            if (lantern != null)
            {
                lantern.SetBlinking(blink);
            }
        }

        if (_pattern == LanternPattern.Orbit)
        {
            UpdateOrbit(speed);
        }
        else
        {
            UpdateSearchlight(speed);
        }
    }

    /// <summary>
    /// サーチライト：提灯を元の位置に置き、細長い光を首振りさせる。
    /// </summary>
    private void UpdateSearchlight(float speed)
    {
        int count = _searchlights.Length;
        for (int i = 0; i < count; i++)
        {
            BossSearchlight searchlight = _searchlights[i];
            if (searchlight == null) continue;

            searchlight.transform.localPosition = _homePositions[i];
            searchlight.SwingEnabled = true;
            searchlight.SetLightShape(_beamLength, _beamLength * 0.1f, _beamAngle);

            // 全部の提灯に同じ速さを渡すので、そろえたタイミングはずれない
            searchlight.SpeedMultiplier = speed;

            if (_alignBeams)
            {
                // 真ん中から左右に、間隔をあけて並べる（6 本なら -2.5〜+2.5 本分）
                float offset = (i - (count - 1) * 0.5f) * _beamSpacing;
                searchlight.Arrange(_fanCenterAngle + offset, _swingAngle);
            }
        }
    }

    /// <summary>
    /// 周回：丸い光の提灯を、広がったり狭まったりする輪に並べて回す。
    /// </summary>
    private void UpdateOrbit(float speed)
    {
        _orbitAngle += _orbitSpeed * speed * Time.deltaTime;
        if (_orbitRadiusPeriod > 0f)
        {
            _orbitRadiusPhase += Time.deltaTime / _orbitRadiusPeriod;
        }

        // コサインで 0〜1 を行き来させて、いちばん狭い〜いちばん広いの間を動かす（いちばん狭いところから始まる）
        float t = (1f - Mathf.Cos(_orbitRadiusPhase * Mathf.PI * 2f)) * 0.5f;
        float radius = Mathf.Lerp(_orbitRadiusMin, _orbitRadiusMax, t);
        float lightRadius = Mathf.Lerp(_orbitLightRadiusMin, _orbitLightRadiusMax, t);

        // 提灯はボスの子なので、ボスのスケールで割って、ワールドの長さで並ぶようにする
        Vector3 scale = transform.lossyScale;
        float scaleX = Mathf.Abs(scale.x) > 0.0001f ? scale.x : 1f;
        float scaleY = Mathf.Abs(scale.y) > 0.0001f ? scale.y : 1f;

        // 上下左右それぞれ、ボスから画面の端（の少し内側）までの長さ。輪の半径をこれより大きくしない
        float maxLeft = radius, maxRight = radius, maxUp = radius, maxDown = radius;
        Camera cam = Camera.main;
        if (_orbitFitToScreen && cam != null && cam.orthographic)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector2 boss = transform.position;
            Vector2 center = cam.transform.position;

            maxLeft = Mathf.Max(0f, boss.x - (center.x - halfWidth) - _orbitScreenMargin);
            maxRight = Mathf.Max(0f, (center.x + halfWidth) - boss.x - _orbitScreenMargin);
            maxUp = Mathf.Max(0f, (center.y + halfHeight) - boss.y - _orbitScreenMargin);
            maxDown = Mathf.Max(0f, boss.y - (center.y - halfHeight) - _orbitScreenMargin);
        }

        int count = _searchlights.Length;
        float slotAngle = 360f / Mathf.Max(1, count + Mathf.Max(0, _orbitEmptySlots));
        for (int i = 0; i < count; i++)
        {
            BossSearchlight searchlight = _searchlights[i];
            if (searchlight == null) continue;

            // 消えた提灯も枠は残すので、提灯が減るほど輪の隙間が増える
            float angle = (_orbitAngle + i * slotAngle) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            // はみ出す方向だけ半径を小さくする（上半分・下半分・左右で別々の楕円になり、つなぎ目はなめらか）
            float radiusX = Mathf.Min(radius, cos < 0f ? maxLeft : maxRight);
            float radiusY = Mathf.Min(radius, sin > 0f ? maxUp : maxDown);
            Vector2 offset = new Vector2(cos * radiusX, sin * radiusY);

            searchlight.transform.localPosition = new Vector3(offset.x / scaleX, offset.y / scaleY, 0f);
            searchlight.SwingEnabled = false;
            searchlight.SetLightShape(lightRadius, lightRadius * _orbitLightSharpness, 360f);
        }
    }
}
