using UnityEngine;

// 敵ではない、白く光るだけの飾り（スケルトンフィッシュの目とまぎらわしくするため）
// 当たり判定はなく、プレイヤーに害はない
// 光る絵は Sprite-Unlit-Default にして、暗闇でも見えるようにする（Light 2D は付けない）
// Swim Speed を 0 にすると、その場でふわふわ漂う光の粒になる
// Swim Speed を 0 より大きくすると、左へ泳いでは止まる「目だけの小魚」になる
public class GlowDecoy : MonoBehaviour
{
    [Tooltip("光る絵（白い丸）")]
    [SerializeField] private SpriteRenderer _glow;

    [Header("ふわふわ上下に漂う")]
    [Tooltip("上下に揺れる幅")]
    [SerializeField] private float _bobHeight = 0.2f;

    [Tooltip("1 秒に何回上下するか")]
    [SerializeField] private float _bobPerSecond = 0.4f;

    [Header("明るさがゆっくり変わる")]
    [Tooltip("一番暗いときの濃さ（0〜1）。1 にすると明滅しない")]
    [Range(0f, 1f)]
    [SerializeField] private float _minAlpha = 0.4f;

    [Tooltip("1 秒に何回明滅するか")]
    [SerializeField] private float _blinkPerSecond = 0.3f;

    [Header("泳ぐ（0 なら泳がない）")]
    [Tooltip("左へ泳ぐ速さ。0 ならその場で漂うだけ")]
    [SerializeField] private float _swimSpeed = 0f;

    [Tooltip("1 回に泳ぐ時間（秒）")]
    [SerializeField] private float _swimTime = 1.2f;

    [Tooltip("止まっている時間（秒）")]
    [SerializeField] private float _restTime = 1.5f;

    [Tooltip("泳ぐ向きを上下に少しぶらす角度（度）")]
    [SerializeField] private float _swimAngleRange = 20f;

    [Header("止まらずに泳ぐ（0 なら使わない）")]
    [Tooltip("左へ一定の速さで泳ぎ続ける速さ。スケルトンフィッシュの Swim Speed と同じにすると見分けがつかなくなる。0 より大きいと、上の「泳ぐ」は使わない")]
    [SerializeField] private float _steadySwimSpeed = 0f;

    // 揺れと明滅を個体ごとにずらすための値
    private float _bobOffset;
    private float _blinkOffset;

    // 光る絵のもとの位置と色
    private Vector3 _glowBasePosition;
    private Color _baseColor;

    // 泳ぐ・止まるの切り替え
    private bool _isSwimming;
    private float _phaseTimer;
    private Vector2 _swimDirection = Vector2.left;

    /// <summary>
    /// もとの位置と色を覚え、動きを個体ごとにずらす。
    /// </summary>
    private void Awake()
    {
        if (_glow != null)
        {
            _glowBasePosition = _glow.transform.localPosition;
            _baseColor = _glow.color;
        }
        _bobOffset = Random.value * Mathf.PI * 2f;
        _blinkOffset = Random.value * Mathf.PI * 2f;
        _phaseTimer = Random.Range(0f, _restTime);
    }

    /// <summary>
    /// 漂う・明滅する・泳ぐを毎フレーム動かす。
    /// </summary>
    private void Update()
    {
        if (_glow == null) return;

        // 上下にふわふわ
        float bob = Mathf.Sin(Time.time * _bobPerSecond * Mathf.PI * 2f + _bobOffset) * _bobHeight;
        _glow.transform.localPosition = _glowBasePosition + Vector3.up * bob;

        // 明るさをゆっくり変える
        float wave = (Mathf.Sin(Time.time * _blinkPerSecond * Mathf.PI * 2f + _blinkOffset) + 1f) * 0.5f;
        Color color = _baseColor;
        color.a = _baseColor.a * Mathf.Lerp(_minAlpha, 1f, wave);
        _glow.color = color;

        if (_steadySwimSpeed > 0f)
        {
            transform.position += Vector3.left * _steadySwimSpeed * Time.deltaTime;
        }
        else if (_swimSpeed > 0f)
        {
            Swim();
        }
    }

    /// <summary>
    /// 少し泳いでは止まる、をくり返す。
    /// </summary>
    private void Swim()
    {
        _phaseTimer -= Time.deltaTime;
        if (_phaseTimer <= 0f)
        {
            _isSwimming = !_isSwimming;
            _phaseTimer = _isSwimming ? _swimTime : _restTime;

            // 泳ぎ出すたびに、左向きを上下に少しぶらす
            if (_isSwimming)
            {
                float angle = Random.Range(-_swimAngleRange, _swimAngleRange) * Mathf.Deg2Rad;
                _swimDirection = new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }

        if (!_isSwimming) return;

        // 泳ぎ始めと終わりはゆっくりにする
        float t = 1f - _phaseTimer / Mathf.Max(_swimTime, 0.01f);
        float ease = Mathf.Sin(t * Mathf.PI);
        transform.position += (Vector3)(_swimDirection * _swimSpeed * ease * Time.deltaTime);
    }
}
