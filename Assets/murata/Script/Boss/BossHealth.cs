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

    // 提灯が全部消えたあとに残る HP（仕様書の「0 本：ほぼ闇。頼りは自機と弾の光」の段階）
    // 最大 HP からこれを引いた分を提灯の数で等分する。0 にすると、最後の提灯が消えると同時に倒れる
    [SerializeField] private int _darkPhaseHp = 200;

    // 提灯。0 番から順に消える
    [SerializeField] private BossLantern[] _lanterns = new BossLantern[0];

    // 敵に入るダメージが上がる距離の境目（EnemyTakeDamage と同じ考え方。近いほど痛い）
    [SerializeField] private float _maxBonusRange = 10f;

    // いちばん近いときのダメージ倍率
    [SerializeField] private float _maxMultiplier = 2f;

    // 倒れてから消えるまでの秒数（BossDefeatEffect が付いていないときだけ使う）
    [SerializeField] private float _destroyDelay = 0.5f;

    // 登場中はダメージを受けないようにするため
    private BossEntrance _entrance;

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
    // 受け取る：怒りレベル（提灯が消えたら +1）・ステージの暗さ・演出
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
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * multiplier));

        Hp = Mathf.Max(0, Hp - finalDamage);
        HpChanged?.Invoke(Hp, _maxHp);

        UpdateLanterns();

        if (Hp <= 0)
        {
            Defeat();
        }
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
        if (_lanterns.Length == 0) return;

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
        }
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
