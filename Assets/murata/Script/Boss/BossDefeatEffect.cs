using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ボス撃破の演出
// 倒れると、赤く点滅しながら震え、提灯がチカチカして消え、最後は沈みながら消えていく
// 倒した瞬間にシーンの Global Light 2D が全部パッと明るくなり、明るい海の中でボスが沈んでいく
// ボスの Prefab の一番上に付ける。BossHealth が倒れたときに Play を呼び、演出が終わってからリザルトへ進む合図を出す
public class BossDefeatEffect : MonoBehaviour
{
    [Header("震える")]
    [Tooltip("震えている秒数。この間、提灯はチカチカする")]
    [SerializeField] private float _shakeDuration = 1.6f;

    [Tooltip("震えの大きさ（マス）")]
    [SerializeField] private float _shakeStrength = 0.25f;

    [Tooltip("赤く光る点滅の間隔（秒）")]
    [SerializeField] private float _flashInterval = 0.1f;

    [Tooltip("点滅したときの色")]
    [SerializeField] private Color _flashColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Header("沈む")]
    [Tooltip("震え終わってから、沈んで消えるまでの秒数")]
    [SerializeField] private float _sinkDuration = 1f;

    [Tooltip("沈む距離（マス）")]
    [SerializeField] private float _sinkDistance = 2f;

    [Header("全体が明るくなる")]
    [Tooltip("倒した瞬間から、シーンの Global Light 2D が明るくなりきるまでの秒数（小さいほどパッと明るくなる）")]
    [SerializeField] private float _brightenDuration = 0.4f;

    [Tooltip("明るくなったときの Global Light 2D の明るさ（Intensity）")]
    [SerializeField] private float _brightIntensity = 1f;

    [Tooltip("明るくなったときの Global Light 2D の色")]
    [SerializeField] private Color _brightColor = new Color(0.75f, 0.9f, 1f, 1f);

    [Tooltip("ボスが沈みきってから、リザルトへ進む合図を出すまでの秒数（明るい海を見せる時間）")]
    [SerializeField] private float _holdAfterBright = 1f;

    [Header("止めるもの")]
    [Tooltip("倒れたら止めるスクリプト。空なら BossSearchlightPhase を探して止める（提灯の点滅をこの演出で動かすため）")]
    [SerializeField] private MonoBehaviour[] _disableOnDefeat = new MonoBehaviour[0];

    // 演出の全体の秒数（明るくなるのは震え始めと同時なので、震える → 沈む → 明るいまま待つ）
    public float Duration => Mathf.Max(_shakeDuration + _sinkDuration, _brightenDuration) + _holdAfterBright;

    /// <summary>
    /// 演出を始める。演出にかかる秒数を返す。
    /// </summary>
    public float Play()
    {
        StopScripts();

        // 自分で位置を動かすので、物理から外す
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;

        StartCoroutine(BrightenRoutine());
        StartCoroutine(PlayRoutine());
        return Duration;
    }

    /// <summary>
    /// 提灯の回転・点滅など、演出の邪魔になるスクリプトを止める。
    /// </summary>
    private void StopScripts()
    {
        if (_disableOnDefeat.Length == 0)
        {
            BossSearchlightPhase phase = GetComponent<BossSearchlightPhase>();
            if (phase != null) phase.enabled = false;
            return;
        }

        foreach (MonoBehaviour script in _disableOnDefeat)
        {
            if (script != null) script.enabled = false;
        }
    }

    /// <summary>
    /// 震える → 提灯を消す → 沈んで消える、の順に進める。
    /// </summary>
    private IEnumerator PlayRoutine()
    {
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        Color[] baseColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            baseColors[i] = sprites[i].color;
        }

        // ついている提灯の光だけをチカチカさせる（光の範囲の当たり判定は BossHealth が切ったまま）
        BossLantern[] lanterns = GetComponentsInChildren<BossLantern>();
        var litLights = new System.Collections.Generic.List<Light2D>();
        foreach (BossLantern lantern in lanterns)
        {
            lantern.SetBlinking(false);
            Light2D light = lantern.GetComponent<Light2D>();
            if (lantern.IsLit && light != null) litLights.Add(light);
        }

        // 震えながら赤く点滅する
        Vector3 basePosition = transform.position;
        float elapsed = 0f;
        while (elapsed < _shakeDuration)
        {
            elapsed += Time.deltaTime;

            // 終わりに近づくほど震えを強くする
            float strength = _shakeStrength * (0.6f + 0.4f * (elapsed / _shakeDuration));
            transform.position = basePosition + (Vector3)(Random.insideUnitCircle * strength);

            bool flash = _flashInterval > 0f && Mathf.FloorToInt(elapsed / _flashInterval) % 2 == 0;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null) sprites[i].color = flash ? baseColors[i] * _flashColor : baseColors[i];
            }

            // 提灯は赤い点滅の 1.5 倍の間隔で、ずらしてチカチカさせる
            for (int i = 0; i < litLights.Count; i++)
            {
                float step = _flashInterval > 0f ? elapsed / (_flashInterval * 1.5f) : 0f;
                litLights[i].enabled = (Mathf.FloorToInt(step) + i) % 2 == 0;
            }
            yield return null;
        }
        transform.position = basePosition;

        foreach (BossLantern lantern in lanterns)
        {
            lantern.SetLit(false);
        }

        // 沈みながら消えていく
        elapsed = 0f;
        while (elapsed < _sinkDuration)
        {
            elapsed += Time.deltaTime;
            float t = _sinkDuration > 0f ? Mathf.Clamp01(elapsed / _sinkDuration) : 1f;

            // だんだん速く沈む
            transform.position = basePosition + Vector3.down * (_sinkDistance * t * t);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color c = baseColors[i];
                c.a *= 1f - t;
                sprites[i].color = c;
            }
            yield return null;
        }
    }

    /// <summary>
    /// 倒した瞬間から、シーンの Global Light 2D を全部明るくする（明るい海の中でボスが沈むのを見せる）。
    /// </summary>
    private IEnumerator BrightenRoutine()
    {
        var globalLights = new System.Collections.Generic.List<Light2D>();
        foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (light.lightType == Light2D.LightType.Global) globalLights.Add(light);
        }
        float[] startIntensities = new float[globalLights.Count];
        Color[] startColors = new Color[globalLights.Count];
        for (int i = 0; i < globalLights.Count; i++)
        {
            startIntensities[i] = globalLights[i].intensity;
            startColors[i] = globalLights[i].color;
        }

        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.deltaTime;
            float t = _brightenDuration > 0f ? Mathf.Clamp01(elapsed / _brightenDuration) : 1f;

            // 一気に明るくなり、最後だけゆっくり
            float eased = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < globalLights.Count; i++)
            {
                if (globalLights[i] == null) continue;
                globalLights[i].intensity = Mathf.Lerp(startIntensities[i], Mathf.Max(startIntensities[i], _brightIntensity), eased);
                globalLights[i].color = Color.Lerp(startColors[i], _brightColor, eased);
            }

            if (t >= 1f) yield break;
            yield return null;
        }
    }

    /// <summary>
    /// 試すとき用。再生中にこのコンポーネントの右上のメニューから呼ぶと、ボスを倒す。
    /// </summary>
    [ContextMenu("ボスを今すぐ倒す")]
    private void TestDefeat()
    {
        BossHealth health = GetComponent<BossHealth>();
        if (health == null || health.IsDefeated) return;
        health.TakeDamage(health.Hp * 10, (Vector2)transform.position + Vector2.left * 100f);
    }
}
