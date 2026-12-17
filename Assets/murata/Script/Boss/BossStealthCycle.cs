using UnityEngine;

// ボス戦の「潜る → 見つかる → 暴れる → 潜る」の流れ
// ・潜る（Hidden）：提灯を消して、暗闇の中をゆっくり泳ぎ回る。自機の光で照らすと「？」のゲージがたまる
//   気づかれる前に弾を当てると、不意打ちで大ダメージ（BossHealth の Sneak Multiplier）
// ・暴れる（Rampage）：「！」になるか撃たれると、提灯をつけて弾を撃ってくる。提灯が少ないほど早く終わる
// ・潜り直す（Diving）：提灯と体がゆっくり暗くなって沈み、暗闇の別の場所へ移る。そのあいだは光に気づかない
// 登場（BossEntrance）が終わったら、提灯をつけたまましばらく姿を見せてから、ゆっくり消えて潜る
// 怒りレベルが上がったら、時間を止めて BossAngerCutin の演出を流す
// ボスの Prefab の一番上（BossHealth と同じところ）に、EnemyAwearness・EnemyLightSensor と一緒に付ける
[RequireComponent(typeof(BossHealth))]
[RequireComponent(typeof(EnemyAwearness))]
public class BossStealthCycle : MonoBehaviour
{
    // 今どの段階か
    private enum Phase
    {
        // 画面の外から泳いで入ってくるところ
        Entering,
        // 入ってきて止まり、提灯をつけたまま姿を見せているところ
        Revealing,
        // 暗闇に潜って泳ぎ回っている
        Hidden,
        // 見つかって暴れている
        Rampage,
        // 暗闇の別の場所へ移っている
        Diving,
        // 倒れた
        Defeated,
    }

    [Header("暗闇で泳ぎ回る")]
    [Tooltip("泳ぎ回る速さ（マス / 秒）")]
    [SerializeField] private float _wanderSpeed = 1.5f;

    [Tooltip("「？」のとき（照らされて怪しんでいるとき）の速さの倍率。小さいほど、怪しんで立ち止まる")]
    [SerializeField] private float _suspiciousSpeedRate = 0.3f;

    [Tooltip("目的地に着いてから、次の目的地へ泳ぎ出すまでの秒数（最小・最大）")]
    [SerializeField] private Vector2 _wanderPause = new Vector2(0.5f, 1.5f);

    [Header("泳ぎ回る範囲（画面の中）")]
    [Tooltip("範囲の左端。画面の真ん中から右へ何マスか（左はマイナス）。小さいほど自機の近くまで来る")]
    [SerializeField] private float _areaLeftFromCenter = -2f;

    [Tooltip("範囲の右端を、画面の右端からどれだけ内側にするか（マス）")]
    [SerializeField] private float _areaRightMargin = 1.5f;

    [Tooltip("範囲の上下を、画面の上下の端からどれだけ内側にするか（マス）")]
    [SerializeField] private float _areaVerticalMargin = 1.5f;

    [Header("暴れる")]
    [Tooltip("提灯が全部残っているときに暴れる秒数")]
    [SerializeField] private float _rampageSecondsFull = 9f;

    [Tooltip("提灯が全部消えたときに暴れる秒数。提灯が減るほど、この秒数に近づく")]
    [SerializeField] private float _rampageSecondsEmpty = 4f;

    [Tooltip("暴れ出したときの画面の揺れの強さ（0 で揺らさない）")]
    [SerializeField] private float _rampageShake = 0.2f;

    [Header("登場のあと")]
    [Tooltip("入ってきて止まってから、潜り始めるまでの秒数（提灯をつけたまま姿を見せる）")]
    [SerializeField] private float _revealSeconds = 2.5f;

    [Header("潜り直す")]
    [Tooltip("提灯と体がゆっくり暗くなって消えていく秒数。そのあと別の場所へ移る")]
    [SerializeField] private float _fadeOutSeconds = 1.5f;

    [Tooltip("消えていくあいだに、下へ沈む距離（マス）")]
    [SerializeField] private float _fadeSinkDistance = 0.6f;

    [Tooltip("暗闇の別の場所へ移るのにかかる秒数")]
    [SerializeField] private float _diveSeconds = 1.5f;

    [Tooltip("潜り直すとき、今の場所から少なくともこれだけ離れた場所を選ぶ（マス）")]
    [SerializeField] private float _diveMinDistance = 5f;

    [Tooltip("潜り終わってから、自機の光に気づき始めるまでの秒数（すぐまた見つからないように）")]
    [SerializeField] private float _ignoreLightAfterDive = 1.5f;

    [Header("目の光（暗闇でかすかに見える目印）")]
    [Tooltip("暗闇でも、ボスの目だけかすかに光らせるか")]
    [SerializeField] private bool _showEyeGlint = true;

    [Tooltip("目の光の位置。ボスの真ん中からのずれ（マス。ボスは左向きなので、目は x がマイナス）")]
    [SerializeField] private Vector2 _eyeOffset = new Vector2(-0.8f, 0.3f);

    [Tooltip("目の光の大きさ（マス）")]
    [SerializeField] private float _eyeSize = 0.4f;

    [Tooltip("潜っている間も目の光を出すか。オフなら、潜っている間は目も消えて、自機のライトで照らさないと見えない")]
    [SerializeField] private bool _showEyeWhileHidden = false;

    [Tooltip("潜っているときの目の光の色（Show Eye While Hidden がオンのときだけ使う）。透明度（A）を下げるほどかすかになる")]
    [SerializeField] private Color _eyeHiddenColor = new Color(0.8f, 0.9f, 1f, 0.35f);

    [Tooltip("暴れているときの目の光の色")]
    [SerializeField] private Color _eyeRampageColor = new Color(1f, 0.3f, 0.2f, 0.9f);

    private BossHealth _health;
    private BossEntrance _entrance;
    private BossAnger _anger;
    private BossShooter _shooter;
    private EnemyAwearness _awareness;
    private EnemyLightSensor _sensor;

    private Phase _phase = Phase.Entering;

    // 今の段階に入ってからの秒数と、その段階の長さ
    private float _phaseTimer;
    private float _phaseDuration;

    // 泳ぎ回るときの目的地と、着いてから待つ残りの秒数
    private Vector3 _wanderTarget;
    private float _pauseLeft;

    // 潜り直すときの出発地と目的地
    private Vector3 _diveFrom;
    private Vector3 _diveTo;

    // 光に気づき始めるまでの残りの秒数
    private float _ignoreLightLeft;

    // 目の光
    private SpriteRenderer _eye;

    // ボスの体の絵（消えていくときに暗くする）
    private SpriteRenderer _bodySprite;

    // 潜り直すときの、消えていく途中か（false なら移っている途中）
    private bool _isFading;

    // 演出を見せた怒りレベル（同じレベルで何度も流さないように）
    private int _shownAngerLevel = 1;

    // 潜っていて、まだ「！」になっていないか（このときに当てると不意打ちになる）
    public bool IsUnaware => _phase == Phase.Hidden && _awareness.CurrentState != AwarenessState.Alerted;

    // 暴れているか
    public bool IsRampaging => _phase == Phase.Rampage;

    /// <summary>
    /// 使う部品を探す。登場が終わるまでは、光に気づかず、弾も撃たない。
    /// </summary>
    private void Awake()
    {
        _health = GetComponent<BossHealth>();
        _entrance = GetComponent<BossEntrance>();
        _anger = GetComponent<BossAnger>();
        _shooter = GetComponent<BossShooter>();
        _awareness = GetComponent<EnemyAwearness>();
        _sensor = GetComponent<EnemyLightSensor>();

        SetSensorEnabled(false);
    }

    /// <summary>
    /// 目の光を作る。登場が終わるまでは弾を撃たない。
    /// </summary>
    private void Start()
    {
        if (_shooter != null) _shooter.enabled = false;
        _bodySprite = GetComponent<SpriteRenderer>();
        if (_showEyeGlint) CreateEye();
        UpdateEye();
    }

    /// <summary>
    /// 倒れたことを受け取れるようにする。
    /// </summary>
    private void OnEnable()
    {
        _health.Defeated += OnDefeated;
        if (_anger != null) _anger.LevelChanged += OnAngerLevelChanged;
    }

    /// <summary>
    /// 受け取るのをやめる。
    /// </summary>
    private void OnDisable()
    {
        _health.Defeated -= OnDefeated;
        if (_anger != null) _anger.LevelChanged -= OnAngerLevelChanged;
    }

    /// <summary>
    /// 今の段階に合わせて、泳いだり、暴れる時間を数えたりする。
    /// </summary>
    private void Update()
    {
        switch (_phase)
        {
            case Phase.Entering:
                if (_entrance == null || _entrance.HasArrived) StartReveal();
                break;
            case Phase.Revealing:
                _phaseTimer += Time.deltaTime;
                if (_phaseTimer >= _revealSeconds) StartDive();
                break;
            case Phase.Hidden:
                UpdateHidden();
                break;
            case Phase.Rampage:
                UpdateRampage();
                break;
            case Phase.Diving:
                UpdateDiving();
                break;
        }
    }

    /// <summary>
    /// 弾が当たったときに BossHealth から呼ばれる。潜っているときに撃たれたら、その場で見つかって暴れ出す。
    /// </summary>
    public void OnHit(bool isSneak)
    {
        if (isSneak)
        {
            // 不意打ちの手応え
            GameFeel.Shake(0.15f, 0.2f);
        }

        if (_phase == Phase.Hidden)
        {
            _awareness.ForceAlert();
            StartRampage();
        }
    }

    /// <summary>
    /// 潜っている間：暗闇を泳ぎ回り、「！」になったら暴れ出す。
    /// </summary>
    private void UpdateHidden()
    {
        // 潜り終わってすぐは、光に気づかない
        if (_ignoreLightLeft > 0f)
        {
            _ignoreLightLeft -= Time.deltaTime;
            if (_ignoreLightLeft <= 0f) SetSensorEnabled(true);
        }

        if (_awareness.CurrentState == AwarenessState.Alerted)
        {
            StartRampage();
            return;
        }

        if (_pauseLeft > 0f)
        {
            _pauseLeft -= Time.deltaTime;
            if (_pauseLeft <= 0f) _wanderTarget = PickPoint(transform.position, 2f);
            return;
        }

        // 怪しんでいる（「？」）あいだは、ゆっくりになる
        float speed = _wanderSpeed;
        if (_awareness.CurrentState == AwarenessState.Suspicious) speed *= _suspiciousSpeedRate;

        // 画面が動いても、範囲の外に出ないようにする
        _wanderTarget = ClampToArea(_wanderTarget);
        transform.position = Vector3.MoveTowards(transform.position, _wanderTarget, speed * Time.deltaTime);

        if ((transform.position - _wanderTarget).sqrMagnitude < 0.01f)
        {
            _pauseLeft = Random.Range(_wanderPause.x, _wanderPause.y);
        }
    }

    /// <summary>
    /// 暴れている間：決めた秒数たったら潜り直す。
    /// </summary>
    private void UpdateRampage()
    {
        _phaseTimer += Time.deltaTime;
        if (_phaseTimer >= _phaseDuration)
        {
            StartDive();
        }
    }

    /// <summary>
    /// 潜り直している間：暗闇の別の場所へ移る。着いたら泳ぎ回り始める。
    /// </summary>
    private void UpdateDiving()
    {
        _phaseTimer += Time.deltaTime;

        // まず、提灯と体をゆっくり暗くしながら少し沈む
        if (_isFading)
        {
            float fade = _fadeOutSeconds > 0f ? Mathf.Clamp01(_phaseTimer / _fadeOutSeconds) : 1f;
            ApplyFade(1f - fade);
            transform.position = _diveFrom + Vector3.down * (_fadeSinkDistance * fade * fade);

            if (fade < 1f) return;

            // 消えきったら、提灯を消して、明るさと体の色を元に戻しておく（次に照らされたとき見えるように）
            SetLanternsHidden(true);
            ApplyFade(1f);
            _isFading = false;
            _phaseTimer = 0f;
            _diveFrom = transform.position;
            _diveTo = PickPoint(transform.position, _diveMinDistance);
            UpdateEye();
        }

        float t = _diveSeconds > 0f ? Mathf.Clamp01(_phaseTimer / _diveSeconds) : 1f;

        // 最初と最後をゆっくりにする
        float eased = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(_diveFrom, _diveTo, eased);

        if (t >= 1f)
        {
            StartHidden();
        }
    }

    /// <summary>
    /// 見つかって暴れ出す。提灯をつけて、弾を撃ち始める。提灯が少ないほど早く終わる。
    /// </summary>
    private void StartRampage()
    {
        _phase = Phase.Rampage;
        _phaseTimer = 0f;

        int total = Mathf.Max(1, _health.LanternCount);
        float litRate = (float)_health.LitLanternCount / total;
        _phaseDuration = Mathf.Lerp(_rampageSecondsEmpty, _rampageSecondsFull, litRate);

        SetLanternsHidden(false);

        if (_shooter != null)
        {
            // 潜っている間に上がった怒りレベルを、撃つ弾の数に反映してから撃ち始める
            if (_anger != null) _shooter.SetAngerLevel(_anger.Level);
            _shooter.enabled = true;
        }

        if (_rampageShake > 0f) GameFeel.Shake(_rampageShake, 0.3f);
        UpdateEye();
    }

    /// <summary>
    /// 提灯を消して、暗闇の別の場所へ移り始める。気づき具合は 0 に戻す。
    /// </summary>
    private void StartDive()
    {
        _phase = Phase.Diving;
        _phaseTimer = 0f;
        _isFading = true;

        // 提灯はまだ消さない。消えていく様子を見せてから消す
        if (_shooter != null) _shooter.enabled = false;

        SetSensorEnabled(false);
        _awareness.ResetToNormal();

        _diveFrom = transform.position;
        UpdateEye();
    }

    /// <summary>
    /// 登場して止まったら、提灯をつけたまましばらく姿を見せる。
    /// </summary>
    private void StartReveal()
    {
        _phase = Phase.Revealing;
        _phaseTimer = 0f;
        UpdateEye();
    }

    /// <summary>
    /// 提灯の明るさ・体の色・目の光を、明るさの割合（1 で元どおり、0 で真っ暗）に合わせる。
    /// </summary>
    private void ApplyFade(float amount)
    {
        foreach (BossLantern lantern in _health.Lanterns)
        {
            if (lantern != null) lantern.SetDim(amount);
        }

        if (_bodySprite != null)
        {
            _bodySprite.color = new Color(amount, amount, amount, 1f);
        }

        if (_eye != null && _isFading)
        {
            _eye.enabled = true;
            Color eyeColor = _eyeRampageColor;
            eyeColor.a *= amount;
            _eye.color = eyeColor;
        }
    }

    /// <summary>
    /// 怒りレベルが上がったら、時間を止めて「怒りレベルが上がった」演出を流す。
    /// </summary>
    private void OnAngerLevelChanged(int level)
    {
        if (_phase == Phase.Defeated || _health.IsDefeated) return;
        if (level <= _shownAngerLevel) return;

        _shownAngerLevel = level;
        BossAngerCutin.Play(level, transform);
    }

    /// <summary>
    /// 移り終わって、暗闇を泳ぎ回り始める。少ししてから光に気づくようになる。
    /// </summary>
    private void StartHidden()
    {
        _phase = Phase.Hidden;
        _phaseTimer = 0f;
        _pauseLeft = Random.Range(_wanderPause.x, _wanderPause.y);
        _wanderTarget = transform.position;

        _ignoreLightLeft = _ignoreLightAfterDive;
        if (_ignoreLightLeft <= 0f) SetSensorEnabled(true);
        UpdateEye();
    }

    /// <summary>
    /// 倒れたら止まる。残っている提灯は、撃破の演出（BossDefeatEffect）のために見えるようにしておく。
    /// </summary>
    private void OnDefeated()
    {
        _phase = Phase.Defeated;
        _isFading = false;
        ApplyFade(1f);
        SetSensorEnabled(false);
        SetLanternsHidden(false);
        if (_eye != null) _eye.gameObject.SetActive(false);

        // 弾を撃つ部品は、倒れたら飛んでいる弾を消す。止めていると消せないので動かしておく
        if (_shooter != null) _shooter.enabled = true;
    }

    /// <summary>
    /// 残っている提灯を、まとめて潜らせる・出す。
    /// </summary>
    private void SetLanternsHidden(bool hidden)
    {
        foreach (BossLantern lantern in _health.Lanterns)
        {
            if (lantern != null) lantern.SetHidden(hidden);
        }
    }

    /// <summary>
    /// 光に気づく部品をつける・止める。
    /// </summary>
    private void SetSensorEnabled(bool enabled)
    {
        if (_sensor != null) _sensor.enabled = enabled;
    }

    /// <summary>
    /// 泳ぎ回る範囲の中から、今の場所から決めた距離以上離れた場所を選ぶ。見つからなければ、いちばん遠かった場所。
    /// </summary>
    private Vector3 PickPoint(Vector3 from, float minDistance)
    {
        Rect area = WanderArea();
        Vector3 best = from;
        float bestDistance = -1f;
        for (int i = 0; i < 12; i++)
        {
            Vector3 point = new Vector3(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax), from.z);
            float distance = Vector2.Distance(point, from);
            if (distance >= minDistance) return point;
            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = point;
            }
        }
        return best;
    }

    /// <summary>
    /// 場所を、泳ぎ回る範囲の中におさめる。
    /// </summary>
    private Vector3 ClampToArea(Vector3 point)
    {
        Rect area = WanderArea();
        point.x = Mathf.Clamp(point.x, area.xMin, area.xMax);
        point.y = Mathf.Clamp(point.y, area.yMin, area.yMax);
        return point;
    }

    /// <summary>
    /// 泳ぎ回る範囲（画面の右側）。カメラがなければ、今の場所のまわり。
    /// </summary>
    private Rect WanderArea()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            return new Rect(transform.position.x - 3f, transform.position.y - 3f, 6f, 6f);
        }

        Vector3 center = cam.transform.position;
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float left = center.x + _areaLeftFromCenter;
        float right = Mathf.Max(left, center.x + halfWidth - _areaRightMargin);
        float bottom = center.y - halfHeight + _areaVerticalMargin;
        float top = Mathf.Max(bottom, center.y + halfHeight - _areaVerticalMargin);
        return Rect.MinMaxRect(left, bottom, right, top);
    }

    /// <summary>
    /// 暗闇でもかすかに見える目の光を、ボスの子として作る。
    /// </summary>
    private void CreateEye()
    {
        GameObject eyeObject = new GameObject("EyeGlint");
        eyeObject.transform.SetParent(transform, false);

        // ボスのスケールに左右されず、決めたマス数の位置・大きさになるようにする
        Vector3 scale = transform.lossyScale;
        float scaleX = Mathf.Abs(scale.x) > 0.0001f ? scale.x : 1f;
        float scaleY = Mathf.Abs(scale.y) > 0.0001f ? scale.y : 1f;
        eyeObject.transform.localPosition = new Vector3(_eyeOffset.x / scaleX, _eyeOffset.y / scaleY, 0f);
        eyeObject.transform.localScale = new Vector3(_eyeSize / scaleX, _eyeSize / scaleY, 1f);

        _eye = eyeObject.AddComponent<SpriteRenderer>();
        _eye.sprite = GameFeel.SoftCircle;
        _eye.sharedMaterial = GameFeel.GlowMaterial;
        _eye.sortingLayerID = SortingLayer.NameToID("Effect");
        _eye.sortingOrder = 5;
    }

    /// <summary>
    /// 目の光の色を、今の段階に合わせる。
    /// </summary>
    private void UpdateEye()
    {
        if (_eye == null) return;

        // 潜っている間（潜り直す途中も含む）は、目の光を消して完全に見えなくする
        bool rampage = _phase == Phase.Rampage || _phase == Phase.Revealing;
        _eye.enabled = rampage || _showEyeWhileHidden;
        _eye.color = rampage ? _eyeRampageColor : _eyeHiddenColor;
    }
}
