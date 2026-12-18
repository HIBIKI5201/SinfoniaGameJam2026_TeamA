using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HP バーの減り方・増え方をわかりやすくする
// ・減ったとき：減った分を赤いバー（Trail）で少し残してから縮める。バーが白く光って、ゆれる
// ・増えたとき：バーが明るく光る
// ・のこりの量：バーの色（緑→黄→赤）と「よゆう／ちゅうい／きけん」の文字、1 発分ごとの区切りで、あと何発たえられるか見える
// ・HP が少ないとき：バーと文字が点滅する
// HP の数字やバーの長さは HudController が決める。ここは見た目だけ
public class HpBarFeedback : MonoBehaviour
{
    [Header("つなぐもの")]
    [Tooltip("自機の HP。空ならシーンから探す")]
    [SerializeField] private PlayerLife _playerLife;

    [Tooltip("HP バー（緑の Filled の Image）")]
    [SerializeField] private Image _fill;

    [Tooltip("減った分を少し残す赤いバー（HP バーの後ろに置く）")]
    [SerializeField] private Image _trail;

    [Tooltip("ゆらすまとまり（HP の文字とバーの親）")]
    [SerializeField] private RectTransform _shakeRoot;

    [Tooltip("区切りの線を置くところ（HP バーと同じ大きさ）。空なら区切りは出さない")]
    [SerializeField] private RectTransform _ticksRoot;

    [Tooltip("「よゆう／ちゅうい／きけん」を出す文字。空なら出さない")]
    [SerializeField] private TMP_Text _stateText;

    [Tooltip("「よゆう／ちゅうい／きけん」の文字を出すか")]
    [SerializeField] private bool _showStateText;

    [Header("区切り")]
    [Tooltip("区切りの間かく（HP いくつごとか）。敵に 1 回当たったときの量にすると、あと何発か数えられる")]
    [SerializeField, Min(1)] private int _hpPerTick = 20;

    [Tooltip("区切りの線の色")]
    [SerializeField] private Color _tickColor = new Color(0f, 0.05f, 0.1f, 0.75f);

    [Tooltip("区切りの線の太さ（ピクセル）")]
    [SerializeField, Min(1f)] private float _tickWidth = 4f;

    [Header("減ったとき")]
    [Tooltip("赤いバーが縮み始めるまでの秒数")]
    [SerializeField, Min(0f)] private float _trailHoldSeconds = 0.4f;

    [Tooltip("赤いバーが縮む速さ（1 秒でバー全体の何割か）")]
    [SerializeField, Min(0.01f)] private float _trailDrainSpeed = 0.8f;

    [Tooltip("白く光る秒数")]
    [SerializeField, Min(0f)] private float _flashSeconds = 0.2f;

    [Tooltip("ゆれの強さ（ピクセル）")]
    [SerializeField, Min(0f)] private float _shakeStrength = 12f;

    [Tooltip("ゆれる秒数")]
    [SerializeField, Min(0f)] private float _shakeSeconds = 0.3f;

    [Header("色")]
    [Tooltip("たくさん残っているときの色")]
    [SerializeField] private Color _highColor = new Color(0.35f, 1f, 0.45f, 1f);

    [Tooltip("半分くらいのときの色")]
    [SerializeField] private Color _midColor = new Color(1f, 0.85f, 0.25f, 1f);

    [Tooltip("この割合以下で「ちゅうい」（0〜1）")]
    [SerializeField, Range(0f, 1f)] private float _midRatio = 0.6f;

    [Tooltip("減ったときに光る色")]
    [SerializeField] private Color _damageFlashColor = new Color(1f, 1f, 1f, 1f);

    [Tooltip("増えたときに光る色")]
    [SerializeField] private Color _healFlashColor = new Color(0.7f, 1f, 0.8f, 1f);

    [Tooltip("少ないときの色（点滅する）")]
    [SerializeField] private Color _lowColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Tooltip("この割合以下で「きけん」（0〜1）")]
    [SerializeField, Range(0f, 1f)] private float _lowRatio = 0.3f;

    private float _ratio = 1f;
    private float _trailRatio = 1f;
    private float _holdLeft;
    private float _flashLeft;
    private Color _flashColor;
    private float _shakeLeft;
    private Vector2 _shakeHome;

    /// <summary>
    /// HP の変化を聞き始める。
    /// </summary>
    private void Start()
    {
        if (_playerLife == null) _playerLife = FindFirstObjectByType<PlayerLife>();
        if (_playerLife != null)
        {
            _playerLife.HpChanged += OnHpChanged;
            _ratio = _trailRatio = _playerLife.MaxHp > 0 ? (float)_playerLife.CurrentHp / _playerLife.MaxHp : 1f;
        }
        if (_shakeRoot != null) _shakeHome = _shakeRoot.anchoredPosition;
        if (_stateText != null) _stateText.gameObject.SetActive(_showStateText);
        SetupTrail();
        ApplyTrail();
        BuildTicks();
    }

    /// <summary>
    /// 聞くのをやめる。
    /// </summary>
    private void OnDestroy()
    {
        if (_playerLife != null) _playerLife.HpChanged -= OnHpChanged;
    }

    /// <summary>
    /// HP が変わったら、減ったか増えたかで演出を変える。
    /// </summary>
    private void OnHpChanged(int current, int max)
    {
        float next = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (next < _ratio)
        {
            // 赤いバーは前の長さのまま残して、少ししてから縮める
            _trailRatio = Mathf.Max(_trailRatio, _ratio);
            _holdLeft = _trailHoldSeconds;
            _flashColor = _damageFlashColor;
            _flashLeft = _flashSeconds;
            _shakeLeft = _shakeSeconds;
        }
        else if (next > _ratio)
        {
            _trailRatio = next;
            _flashColor = _healFlashColor;
            _flashLeft = _flashSeconds * 2f;
        }
        _ratio = next;
    }

    /// <summary>
    /// 赤いバー・光・ゆれ・点滅を進める（ヒットストップ中も動くように実時間で）。
    /// </summary>
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // 赤いバー
        if (_holdLeft > 0f) _holdLeft -= dt;
        else if (_trailRatio > _ratio) _trailRatio = Mathf.Max(_ratio, _trailRatio - _trailDrainSpeed * dt);
        ApplyTrail();

        // のこりの量で色と文字を変える。きけんのときは点滅させる
        bool low = _ratio <= _lowRatio;
        Color levelColor = low ? _lowColor : (_ratio <= _midRatio ? _midColor : _highColor);
        if (low && _ratio > 0f)
        {
            float pulse = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * 2.5f) * 0.5f + 0.5f;
            levelColor = Color.Lerp(_lowColor, new Color(1f, 0.75f, 0.75f, 1f), pulse * 0.6f);
        }
        UpdateStateText(levelColor);

        // バーの色
        if (_fill != null)
        {
            Color color = levelColor;
            if (_flashLeft > 0f)
            {
                _flashLeft -= dt;
                float t = Mathf.Clamp01(_flashLeft / Mathf.Max(0.01f, _flashSeconds));
                color = Color.Lerp(color, _flashColor, t);
            }
            _fill.color = color;
        }

        // ゆれ
        if (_shakeRoot != null)
        {
            if (_shakeLeft > 0f)
            {
                _shakeLeft -= dt;
                float strength = _shakeStrength * Mathf.Clamp01(_shakeLeft / Mathf.Max(0.01f, _shakeSeconds));
                _shakeRoot.anchoredPosition = _shakeHome + Random.insideUnitCircle * strength;
            }
            else
            {
                _shakeRoot.anchoredPosition = _shakeHome;
            }
        }
    }

    /// <summary>
    /// 「よゆう／ちゅうい／きけん」の文字と色を変える。
    /// </summary>
    private void UpdateStateText(Color color)
    {
        if (_stateText == null || !_showStateText) return;
        string state = _ratio <= 0f ? "" : (_ratio <= _lowRatio ? "きけん!" : (_ratio <= _midRatio ? "ちゅうい" : "よゆう"));
        if (_stateText.text != state) _stateText.text = state;
        _stateText.color = color;
    }

    /// <summary>
    /// 1 発分（_hpPerTick）ごとに、バーの上へ区切りの線を置く。
    /// </summary>
    private void BuildTicks()
    {
        if (_ticksRoot == null || _playerLife == null || _playerLife.MaxHp <= _hpPerTick) return;

        int max = _playerLife.MaxHp;
        for (int hp = _hpPerTick; hp < max; hp += _hpPerTick)
        {
            GameObject tick = new GameObject($"Tick{hp}", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)tick.transform;
            rect.SetParent(_ticksRoot, false);
            float x = (float)hp / max;
            rect.anchorMin = new Vector2(x, 0.15f);
            rect.anchorMax = new Vector2(x, 0.85f);
            rect.sizeDelta = new Vector2(_tickWidth, 0f);
            rect.anchoredPosition = Vector2.zero;
            Image image = tick.GetComponent<Image>();
            image.color = _tickColor;
            image.raycastTarget = false;
        }
    }

    /// <summary>
    /// 赤いバーを、HP バーと同じ形の Filled にする。
    /// </summary>
    private void SetupTrail()
    {
        if (_trail == null) return;
        _trail.type = Image.Type.Filled;
        _trail.fillMethod = Image.FillMethod.Horizontal;
        _trail.fillOrigin = (int)Image.OriginHorizontal.Left;
    }

    /// <summary>
    /// 赤いバーの長さを反映する。
    /// </summary>
    private void ApplyTrail()
    {
        if (_trail != null) _trail.fillAmount = _trailRatio;
    }
}
