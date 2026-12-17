using UnityEngine;
using UnityEngine.Rendering.Universal;

// ボスの提灯 1 つ分。暖色の Light 2D をつけたり消したり、点滅させたりする
// ボスの子に 6 つ置き、BossHealth の Lanterns に並べる
// 同じ GameObject に光の範囲（LightArea の Collider2D）があれば、光と一緒につけたり消したりする
[RequireComponent(typeof(Light2D))]
public class BossLantern : MonoBehaviour
{
    // 点滅のとき、ついている秒数
    [SerializeField, Tooltip("点滅のとき、ついている秒数")] private float _blinkOnTime = 0.5f;

    // 点滅のとき、消えている秒数
    [SerializeField, Tooltip("点滅のとき、消えている秒数（この間は当たり判定もない）")] private float _blinkOffTime = 0.2f;

    // 同じ GameObject に付いている Light 2D
    private Light2D _light;

    // 同じ GameObject に付いている光の範囲（なくてもよい）
    private Collider2D _area;

    // 点滅の経過時間
    private float _blinkTimer;

    // ついているか（点滅中の消えている瞬間も「ついている」に数える）
    public bool IsLit { get; private set; } = true;

    // 点滅しているか
    public bool IsBlinking { get; private set; }

    // ボスが暗闇に潜っている間は、残っている提灯も光らせない（BossStealthCycle が切り替える）
    // 「消えた（壊れた）」とは別。潜りから出たら、残っている提灯はまた光る
    public bool IsHidden { get; private set; }

    private void Awake()
    {
        FindComponents();
    }

    /// <summary>
    /// 点滅中なら、時間に合わせて光をつけたり消したりする。
    /// </summary>
    private void Update()
    {
        if (!IsLit || !IsBlinking || IsHidden) return;

        float cycle = _blinkOnTime + _blinkOffTime;
        if (cycle <= 0f) return;

        _blinkTimer += Time.deltaTime;
        ApplyVisible(_blinkTimer % cycle < _blinkOnTime);
    }

    /// <summary>
    /// 提灯をつける・消す。
    /// </summary>
    public void SetLit(bool lit)
    {
        IsLit = lit;
        ApplyVisible(lit);
    }

    /// <summary>
    /// 点滅を始める・やめる。消えている提灯は点滅しない。
    /// </summary>
    public void SetBlinking(bool blinking)
    {
        if (IsBlinking == blinking) return;

        IsBlinking = blinking;
        _blinkTimer = 0f;
        ApplyVisible(IsLit);
    }

    // 光の元の明るさ（SetDim で暗くする前の値。まだ覚えていなければ -1）
    private float _baseIntensity = -1f;

    /// <summary>
    /// 光の明るさを、元の明るさの何割にするか決める（1 で元どおり、0 で真っ暗）。潜るときにゆっくり消すのに使う。
    /// </summary>
    public void SetDim(float amount)
    {
        FindComponents();
        if (_baseIntensity < 0f) _baseIntensity = _light.intensity;
        _light.intensity = _baseIntensity * Mathf.Clamp01(amount);
    }

    /// <summary>
    /// 暗闇に潜っている間は光らせない・潜りから出たらまた光らせる。消えた提灯はそのまま消えている。
    /// </summary>
    public void SetHidden(bool hidden)
    {
        IsHidden = hidden;
        _blinkTimer = 0f;
        ApplyVisible(IsLit);
    }

    /// <summary>
    /// 光と光の範囲を、見える・見えないに合わせる。潜っている間はいつも見えない。
    /// </summary>
    private void ApplyVisible(bool visible)
    {
        FindComponents();
        visible = visible && !IsHidden;

        _light.enabled = visible;
        if (_area != null)
        {
            _area.enabled = visible;
        }
    }

    /// <summary>
    /// 同じ GameObject の Light 2D と光の範囲を探す（Awake より前に呼ばれても動くように）。
    /// </summary>
    private void FindComponents()
    {
        if (_light == null)
        {
            _light = GetComponent<Light2D>();
        }
        if (_area == null)
        {
            _area = GetComponent<Collider2D>();
        }
    }
}
