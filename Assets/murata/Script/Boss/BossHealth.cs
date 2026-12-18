using System;
using UnityEngine;

// ボスの HP と提灯（6 つ）
// HP を提灯の数で等分し、区切りを下回るたびに提灯を 1 つずつ消す。HP が 0 になったら倒れる
// ボスの Prefab の一番上に付ける。自機の弾（PlayerBullet）は IDamageable を探して TakeDamage を呼ぶ
public class BossHealth : MonoBehaviour, IDamageable
{
    // 最大 HP（仕様書ではまだ未決定。通しプレイで決める）
    // 弾 1 発 10〜20 ダメージ、0.3 秒に 1 発なので、1200 なら 20〜40 秒くらい
    [SerializeField] private int _maxHp = 1200;

    [Header("不意打ち")]
    [Tooltip("暗闇に潜っていて、まだ「！」になっていないときに当てたダメージの倍率（BossStealthCycle が付いているときだけ）")]
    [SerializeField] private float _sneakMultiplier = 3f;

    [Header("ダメージの数字")]
    [Tooltip("弾が当たったときに、与えたダメージの数字を浮かべるか")]
    [SerializeField] private bool _showDamagePopup = true;

    [Tooltip("数字を出す位置を、ボスの中心からどれだけばらつかせるか（横・縦）")]
    [SerializeField] private Vector2 _popupSpread = new Vector2(1.2f, 0.8f);

    [Tooltip("ふつうのダメージの数字の色")]
    [SerializeField] private Color _popupColor = new Color(1f, 1f, 1f, 1f);

    [Tooltip("ふつうのダメージの数字の大きさ")]
    [SerializeField] private float _popupFontSize = 4f;

    [Tooltip("近距離の倍率がこれ以上なら「強い一撃」として、数字を大きく色を変える")]
    [SerializeField] private float _strongHitMultiplier = 1.5f;

    [Tooltip("強い一撃の数字の色")]
    [SerializeField] private Color _strongPopupColor = new Color(1f, 0.7f, 0.2f, 1f);

    [Tooltip("強い一撃の数字の大きさ")]
    [SerializeField] private float _strongPopupFontSize = 6f;

    // 提灯が全部消えたあとに残る HP（仕様書の「0 本：ほぼ闇。頼りは自機と弾の光」の段階）
    // 最大 HP からこれを引いた分を提灯の数で等分する。0 にすると、最後の提灯が消えると同時に倒れる
    [SerializeField] private int _darkPhaseHp = 200;

    // 提灯。0 番から順に消える
    [SerializeField] private BossLantern[] _lanterns = new BossLantern[0];

    [Tooltip("オンにすると、ダメージを受けても提灯が消えない（倒れるまで全部ついたまま）")]
    [SerializeField] private bool _keepLanternsLit = true;

    [Header("BGM")]
    [Tooltip("HP がこの割合以下になったら、BGM をピンチの曲（BossPinch）に切り替える（0〜1）")]
    [SerializeField, Range(0f, 1f)] private float _pinchBgmRatio = 0.5f;

    // ピンチの曲に切り替えたか（1 回だけにするため）
    private bool _isPinchBgm;

    // 敵に入るダメージが上がる距離の境目（EnemyTakeDamage と同じ考え方。近いほど痛い）
    [SerializeField] private float _maxBonusRange = 10f;

    // いちばん近いときのダメージ倍率
    [SerializeField] private float _maxMultiplier = 2f;

    // 倒れてから消えるまでの秒数（BossDefeatEffect が付いていないときだけ使う）
    [SerializeField] private float _destroyDelay = 0.5f;

    // 登場中はダメージを受けないようにするため
    private BossEntrance _entrance;

    // 暗闇に潜る・見つかる・暴れるの流れ（なくてもよい。あれば不意打ちで大ダメージになる）
    private BossStealthCycle _stealth;

    // 今の HP
    public int Hp { get; private set; }

    // 最大 HP
    public int MaxHp => _maxHp;

    // ついている提灯の数
    public int LitLanternCount { get; private set; }

    // 提灯の数（ふつうは 6）
    public int LanternCount => _lanterns.Length;

    // 提灯（0 番から順に消える）。BossSearchlightPhase が速さや点滅を変えるのに使う
    public System.Collections.Generic.IReadOnlyList<BossLantern> Lanterns => _lanterns;

    // もう倒れたか
    public bool IsDefeated { get; private set; }

    // 提灯が 1 つ消えた。引数は残りの提灯の数
    // 受け取る：ステージの暗さ・演出
    public event Action<int> LanternLost;

    // HP が変わった。引数は今の HP と最大 HP。受け取る：ボスの HP の表示
    public event Action<int, int> HpChanged;

    // 倒れた。GameEvents.RaiseBossDefeated() の前に呼ぶ
    public event Action Defeated;

    /// <summary>
    /// HP を満タンにして、提灯を全部つける。
    /// </summary>
    private void Awake()
    {
        _entrance = GetComponent<BossEntrance>();
        _stealth = GetComponent<BossStealthCycle>();

        Hp = _maxHp;
        LitLanternCount = _lanterns.Length;
        foreach (BossLantern lantern in _lanterns)
        {
            if (lantern != null)
            {
                lantern.SetLit(true);
            }
        }
    }

    /// <summary>
    /// ダメージを受ける。近いほどダメージが上がる。区切りを下回ったら提灯を消し、0 になったら倒れる。
    /// </summary>
    public void TakeDamage(int damage, Vector2 from)
    {
        if (IsDefeated) return;

        // 泳いで入ってくる途中は効かない
        if (_entrance != null && !_entrance.HasArrived) return;

        float distance = Vector2.Distance(from, transform.position);
        float closeness = Mathf.Clamp01(1f - (distance / _maxBonusRange));
        float multiplier = Mathf.Lerp(1f, _maxMultiplier, closeness);

        // 暗闇に潜っていて気づかれていないときに当てたら、不意打ちで大ダメージ
        bool isSneak = _stealth != null && _stealth.IsUnaware;
        if (isSneak) multiplier *= _sneakMultiplier;

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * multiplier));

        Hp = Mathf.Max(0, Hp - finalDamage);
        HpChanged?.Invoke(Hp, _maxHp);

        if (_showDamagePopup)
        {
            ShowDamagePopup(finalDamage, multiplier);
        }

        // 撃たれたことをボスに気づかせる（潜っている途中なら、そこで見つかって暴れ出す）
        if (_stealth != null) _stealth.OnHit(isSneak);

        UpdatePinchBgm();
        UpdateLanterns();

        if (Hp <= 0)
        {
            Defeat();
        }
    }

    /// <summary>
    /// ボスの体のあたりに、与えたダメージの数字を出す。近くから当てた強い一撃は大きく色を変える。
    /// </summary>
    private void ShowDamagePopup(int damage, float multiplier)
    {
        Vector3 offset = new Vector3(
            UnityEngine.Random.Range(-_popupSpread.x, _popupSpread.x),
            UnityEngine.Random.Range(-_popupSpread.y, _popupSpread.y),
            0f);

        bool isStrong = multiplier >= _strongHitMultiplier;
        DamagePopup.Spawn(
            transform.position + offset,
            damage,
            isStrong ? _strongPopupColor : _popupColor,
            isStrong ? _strongPopupFontSize : _popupFontSize);
    }

    // 提灯が全部消えたあとに残る HP（最大 HP より大きくならないようにした値）
    private int DarkPhaseHp => Mathf.Clamp(_darkPhaseHp, 0, _maxHp);

    // 提灯の段階に使う HP（最大 HP から、暗闇の段階の分を引いたもの）
    private int LanternPhaseHp => _maxHp - DarkPhaseHp;

    // 提灯が全部消えて、暗闇の段階に入ったか
    public bool IsDarkPhase => LitLanternCount == 0 && !IsDefeated;

    /// <summary>
    /// 今の HP に合わせて、区切りを下回った分の提灯を消す。
    /// </summary>
    private void UpdateLanterns()
    {
        if (_lanterns.Length == 0 || _keepLanternsLit) return;

        // 提灯の段階の HP を提灯の数で等分したとき、今いくつ残っているべきか
        // 端数は切り上げ（提灯の段階の HP が少しでも残っていれば 1 つは残る）。暗闇の段階に入ったら 0
        int lanternHpLeft = Mathf.Max(0, Hp - DarkPhaseHp);
        int shouldBeLit = LanternPhaseHp > 0
            ? Mathf.CeilToInt((float)lanternHpLeft * _lanterns.Length / LanternPhaseHp)
            : 0;

        while (LitLanternCount > shouldBeLit)
        {
            // 0 番から順に消す
            int index = _lanterns.Length - LitLanternCount;
            LitLanternCount--;

            if (_lanterns[index] != null)
            {
                _lanterns[index].SetLit(false);
            }

            LumenSound.PlaySe(SeType.BossLanternOff);
            LanternLost?.Invoke(LitLanternCount);

            // 提灯が消えた手応え：画面を揺らし、一瞬止め、提灯の場所で光を弾けさせる
            GameFeel.Shake(0.25f, 0.35f);
            GameFeel.HitStop(0.08f);
            if (_lanterns[index] != null) GameFeel.Burst(_lanterns[index].transform.position, new Color(1f, 0.6f, 0.2f, 1f));
        }
    }

    /// <summary>
    /// HP が決めた割合を切ったら、1 回だけ BGM をピンチの曲にする（曲が入っていなければ今の曲のまま）。
    /// </summary>
    private void UpdatePinchBgm()
    {
        if (_isPinchBgm || Hp <= 0 || Hp > _maxHp * _pinchBgmRatio) return;
        _isPinchBgm = true;
        if (LumenSound.HasBgm(BgmType.BossPinch)) LumenSound.PlayBgm(BgmType.BossPinch);
    }

    /// <summary>
    /// 倒れる。ほかの機能に知らせて、少ししてから消える。
    /// </summary>
    private void Defeat()
    {
        IsDefeated = true;

        // もう弾が当たらないように、当たり判定を切る
        foreach (Collider2D body in GetComponentsInChildren<Collider2D>())
        {
            body.enabled = false;
        }

        Defeated?.Invoke();
        LumenSound.PlaySe(SeType.BossDefeated);
        // 倒した手応え：大きく揺らす
        GameFeel.Shake(0.45f, 0.7f);

        // 撃破の演出が終わってから、ほかの機能に知らせる
        // GameFlowController は知らせを受けるとすぐ時間を止めるので、演出はその前に流しきる
        BossDefeatEffect effect = GetComponent<BossDefeatEffect>();
        float wait = effect != null ? effect.Play() : _destroyDelay;
        StartCoroutine(FinishDefeat(wait));
    }

    /// <summary>
    /// 演出が終わるのを待ってから、ボスを倒した合図を出して消える。
    /// </summary>
    private System.Collections.IEnumerator FinishDefeat(float wait)
    {
        yield return new WaitForSeconds(wait);

        // BGM を止める・タイムを止める・リザルトへ進む（SceneBgm・BossTimeScore・GameFlowController が受け取る）
        GameEvents.RaiseBossDefeated();

        Destroy(gameObject);
    }

    /// <summary>
    /// 試すとき用。再生中にこのコンポーネントの右上のメニューから呼ぶと、提灯 1 つ分のダメージを受ける。
    /// </summary>
    [ContextMenu("提灯 1 つ分のダメージを受ける")]
    private void TestDamageOneLantern()
    {
        if (_entrance != null && !_entrance.HasArrived) return;

        // 提灯が全部消えたあとは、暗闇の段階の HP をまとめて削る
        int perLantern = LitLanternCount > 0
            ? Mathf.CeilToInt((float)LanternPhaseHp / _lanterns.Length)
            : Hp;
        // 近距離の倍率がかからないように、遠くから撃ったことにする
        TakeDamage(perLantern, (Vector2)transform.position + Vector2.left * (_maxBonusRange + 1f));
    }
}
