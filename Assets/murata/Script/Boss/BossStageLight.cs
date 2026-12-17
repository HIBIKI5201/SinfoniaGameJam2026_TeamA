using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ボス戦の海の明るさ
// ボスが出てくると海全体が明るくなり、提灯が決まった数（ふつうは 2 つ）消えるたびに 1 段ずつ暗くなる
// 提灯が全部消えると、道中と同じ暗さに戻る（仕様書の「0 本：ほぼ闇。頼りは自機と弾の光」）
// 倒したあとは BossDefeatEffect が明るくするので、ここは止まる
// ボスの Prefab の一番上に付ける。シーンの Global Light 2D を全部探して明るさと色を変える
[RequireComponent(typeof(BossHealth))]
public class BossStageLight : MonoBehaviour
{
    [Header("明るさ")]
    [Tooltip("ボス戦が始まったとき（提灯が全部ついているとき）の Global Light 2D の明るさ（Intensity）")]
    [SerializeField] private float _brightIntensity = 0.8f;

    [Tooltip("ボス戦が始まったときの Global Light 2D の色")]
    [SerializeField] private Color _brightColor = new Color(0.6f, 0.75f, 0.95f, 1f);

    [Tooltip("提灯がいくつ消えるごとに 1 段暗くするか")]
    [SerializeField] private int _lanternsPerStep = 2;

    [Header("切り替わる速さ")]
    [Tooltip("ボスが出てきてから、明るくなりきるまでの秒数")]
    [SerializeField] private float _enterFadeDuration = 2f;

    [Tooltip("1 段暗くなるのにかかる秒数")]
    [SerializeField] private float _stepFadeDuration = 1f;

    private BossHealth _health;

    // シーンの Global Light 2D と、ボス戦の前の明るさ・色（いちばん暗い段階はここに戻す）
    private readonly List<Light2D> _lights = new List<Light2D>();
    private readonly List<float> _darkIntensities = new List<float>();
    private readonly List<Color> _darkColors = new List<Color>();

    // 今の暗さ（0 = 明るい、1 = 道中と同じ暗さ）と、向かっている暗さ
    private float _darkness = 1f;
    private float _targetDarkness;

    // 今の切り替えの速さ（秒）
    private float _fadeDuration;

    /// <summary>
    /// シーンの Global Light 2D を探して、今の明るさと色を覚える。明るくなり始める。
    /// </summary>
    private void Awake()
    {
        _health = GetComponent<BossHealth>();

        foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (light.lightType != Light2D.LightType.Global) continue;
            _lights.Add(light);
            _darkIntensities.Add(light.intensity);
            _darkColors.Add(light.color);
        }

        if (_lights.Count == 0)
        {
            Debug.LogWarning($"{name} の BossStageLight：シーンに Global Light 2D がないので、明るさを変えられません", this);
        }

        _darkness = 1f;
        _targetDarkness = 0f;
        _fadeDuration = _enterFadeDuration;
    }

    /// <summary>
    /// 提灯が消えたことと、倒れたことを受け取れるようにする。
    /// </summary>
    private void OnEnable()
    {
        _health.LanternLost += OnLanternLost;
        _health.Defeated += OnDefeated;
    }

    /// <summary>
    /// 受け取るのをやめる。
    /// </summary>
    private void OnDisable()
    {
        _health.LanternLost -= OnLanternLost;
        _health.Defeated -= OnDefeated;
    }

    /// <summary>
    /// 向かっている暗さまで、少しずつ明るさを変える。
    /// </summary>
    private void Update()
    {
        if (Mathf.Approximately(_darkness, _targetDarkness)) return;

        float speed = _fadeDuration > 0f ? Time.deltaTime / _fadeDuration : 1f;
        _darkness = Mathf.MoveTowards(_darkness, _targetDarkness, speed);
        Apply();
    }

    /// <summary>
    /// 今の暗さを Global Light 2D に反映する。
    /// </summary>
    private void Apply()
    {
        // 最初と最後をゆっくりにする
        float t = _darkness * _darkness * (3f - 2f * _darkness);
        for (int i = 0; i < _lights.Count; i++)
        {
            if (_lights[i] == null) continue;
            _lights[i].intensity = Mathf.Lerp(_brightIntensity, _darkIntensities[i], t);
            _lights[i].color = Color.Lerp(_brightColor, _darkColors[i], t);
        }
    }

    /// <summary>
    /// 提灯が決まった数だけ消えるたびに、1 段暗くする。全部消えたら道中と同じ暗さにする。
    /// </summary>
    private void OnLanternLost(int remaining)
    {
        int total = _health.LanternCount;
        if (total <= 0) return;

        int perStep = Mathf.Max(1, _lanternsPerStep);
        int steps = Mathf.CeilToInt((float)total / perStep);
        int lostSteps = Mathf.Min(steps, (total - remaining) / perStep);
        if (remaining == 0) lostSteps = steps;

        _targetDarkness = (float)lostSteps / steps;
        _fadeDuration = _stepFadeDuration;
    }

    /// <summary>
    /// 倒れたら止まる（ここから先は BossDefeatEffect が明るくする）。
    /// </summary>
    private void OnDefeated()
    {
        enabled = false;
    }
}
