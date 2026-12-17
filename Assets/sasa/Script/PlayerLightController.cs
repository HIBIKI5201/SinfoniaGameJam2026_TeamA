
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 潜水艇のライトに関する情報を管理する。
/// </summary>
[RequireComponent(typeof(Light2D))]
public class PlayerLightController : MonoBehaviour
{
    // ライトを消したりつけたりできるか（F キー / パッドの左のボタン）
    // 消すと敵に気づかれにくくなるが、敵が見えなくなる。企画書の講評で勧められた「プレイヤーが選ぶ駆け引き」
    // 使わないことにしたらオフにする
    [SerializeField] private bool _canToggle = true;

    // 始まったときにライトをつけておくか
    [SerializeField] private bool _startOn = true;

    // 同じGameObjectに付いているLight 2D
    private Light2D _light;

    // 同じGameObjectに付いている光の範囲（LightArea の Collider2D）。ライトと一緒に消す
    private Collider2D _lightAreaCollider;

    private LumenInput _input;

    /// <summary>
    /// ライトの外側の半径を取得する。
    /// </summary>
    public float Radius => _light.pointLightOuterRadius;

    /// <summary>
    /// ライトが扇形（360 度より狭い）かを取得する。
    /// </summary>
    public bool IsCone => _light.pointLightOuterAngle < 359.9f;

    // ライトがついているか
    public bool IsOn { get; private set; }

    private void Awake()
    {
        // Light 2Dを取得する
        _light = GetComponent<Light2D>();
        _lightAreaCollider = GetComponent<Collider2D>();

        _input = new LumenInput();

        SetOn(_startOn);
    }

    private void OnEnable()
    {
        _input.Player.Enable();
    }

    private void OnDisable()
    {
        _input.Player.Disable();
    }

    private void OnDestroy()
    {
        _input.Dispose();
    }

    private void Update()
    {
        if (!_canToggle) return;

        if (_input.Player.Light.WasPressedThisFrame())
        {
            SetOn(!IsOn);
        }
    }

    /// <summary>
    /// ライトをつける・消す。消すと光の範囲も消えるので、ライトで敵に気づかれなくなる。
    /// </summary>
    public void SetOn(bool on)
    {
        IsOn = on;
        _light.enabled = on;

        // 光の範囲を消すと、中にいた敵には OnTriggerExit2D が届く
        if (_lightAreaCollider != null)
        {
            _lightAreaCollider.enabled = on;
        }
    }
}
