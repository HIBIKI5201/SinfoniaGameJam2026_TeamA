using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 金色の魚の見た目
// 自機の光は水色なので、ふつうのライトで照らすと金色が緑っぽくなってしまう
// そこで本体と星はライトの影響を受けない材質で描き、明るさは自分で計算する
// 自機の光・弾の光に入っているとき、光の中心に近いほど明るく、光のふち（暗い所）に行くほど暗くする
// 暗い所では今までどおり見えないまま、しっかり照らされたときは本物の金色に見える
// 照らされている間は、まわりに小さい十字の星をランダムにピカッと出し、本体の色もゆっくりゆらす
// 星の絵はプログラムで描いた十字（素材は使わない）
// 敵の Prefab の一番上（本体の SpriteRenderer と体の Collider2D がある所）に付ける
public class GoldSparkle : MonoBehaviour
{
    [Tooltip("本体の SpriteRenderer。空なら同じ物から探す")]
    [SerializeField] private SpriteRenderer _body;

    [Tooltip("光に入っているかを調べる体の当たり判定。空なら同じ物から探す")]
    [SerializeField] private Collider2D _bodyCollider;

    [Tooltip("光の中心からふちへ、どれだけ急に暗くなるか。大きいほど、ふちの方が早く暗くなる")]
    [SerializeField, Min(0.1f)] private float _falloffPower = 2f;

    [Tooltip("明るさの倍率。小さいほど、しっかり照らさないと見えない")]
    [SerializeField, Min(0f)] private float _brightness = 0.5f;

    [Tooltip("明るさが変わる速さ（1 秒にどれだけ変わるか。1 で全部）")]
    [SerializeField, Min(0.1f)] private float _fadeSpeed = 6f;

    [Tooltip("同時に出せる星の数")]
    [SerializeField, Min(1)] private int _starCount = 4;

    [Tooltip("星が出てから消えるまでの秒数")]
    [SerializeField, Min(0.05f)] private float _starLife = 0.45f;

    [Tooltip("次の星が出るまでの秒数（この範囲でランダム）")]
    [SerializeField] private Vector2 _interval = new Vector2(0.08f, 0.3f);

    [Tooltip("星が出る範囲（本体の中心からの横・縦の半分の幅、マス）")]
    [SerializeField] private Vector2 _area = new Vector2(0.8f, 0.6f);

    [Tooltip("星の大きさ（マス）。この範囲でランダム")]
    [SerializeField] private Vector2 _starSize = new Vector2(0.25f, 0.45f);

    [Tooltip("星の色")]
    [SerializeField] private Color _starColor = new Color(1f, 0.97f, 0.7f, 1f);

    [Tooltip("本体の色を、白とこの色の間でゆっくり行き来させる（キラッと光って見える）。白なら変えない")]
    [SerializeField] private Color _shimmerColor = new Color(1f, 0.85f, 0.55f, 1f);

    [Tooltip("本体の色が 1 往復する秒数")]
    [SerializeField, Min(0.1f)] private float _shimmerPeriod = 1.2f;

    // 全部の金色の魚で使い回す十字の星の絵と、ライトの影響を受けない材質
    private static Sprite _starSprite;
    private static Material _unlitMaterial;

    private SpriteRenderer[] _stars;
    private float[] _ages;
    private float[] _sizes;
    private float _nextTime;
    private Color _baseColor;

    // 今の明るさ（0 で真っ暗、1 で照らされている）
    private float _visible;

    // 体に重なっている当たり判定（毎回作らないように使い回す）
    private readonly List<Collider2D> _overlaps = new List<Collider2D>();

    // 重なりを調べる条件（光の範囲はトリガーなので含める）
    private ContactFilter2D _filter;

    /// <summary>
    /// 本体の材質を替えて、星を作って本体の前に置く。
    /// </summary>
    private void Awake()
    {
        if (_body == null) _body = GetComponent<SpriteRenderer>();
        if (_bodyCollider == null) _bodyCollider = GetComponent<Collider2D>();
        _filter = new ContactFilter2D { useTriggers = true };
        if (_starSprite == null) _starSprite = CreateStarSprite(9);
        if (_unlitMaterial == null) _unlitMaterial = new Material(Shader.Find("Sprites/Default"));

        if (_body != null)
        {
            _baseColor = _body.color;
            _body.sharedMaterial = _unlitMaterial;
            _body.color = new Color(0f, 0f, 0f, _baseColor.a);
        }

        _stars = new SpriteRenderer[_starCount];
        _ages = new float[_starCount];
        _sizes = new float[_starCount];
        for (int i = 0; i < _starCount; i++)
        {
            GameObject star = new GameObject("Sparkle");
            star.transform.SetParent(transform, false);
            SpriteRenderer renderer = star.AddComponent<SpriteRenderer>();
            renderer.sprite = _starSprite;
            renderer.sharedMaterial = _unlitMaterial;
            if (_body != null)
            {
                renderer.sortingLayerID = _body.sortingLayerID;
                renderer.sortingOrder = _body.sortingOrder + 1;
            }
            renderer.enabled = false;
            _stars[i] = renderer;
            _ages[i] = -1f;
        }
    }

    /// <summary>
    /// 光に入っているかで明るさを変え、星を出す・育てる・消す。本体の色もゆらす。
    /// </summary>
    private void Update()
    {
        float dt = Time.deltaTime;

        _visible = Mathf.MoveTowards(_visible, MeasureLight(), _fadeSpeed * dt);

        if (_visible > 0f && Time.time >= _nextTime)
        {
            SpawnStar();
            _nextTime = Time.time + Random.Range(_interval.x, _interval.y);
        }

        Color starColor = _starColor;
        starColor.a *= _visible;
        for (int i = 0; i < _stars.Length; i++)
        {
            if (_ages[i] < 0f) continue;
            _ages[i] += dt;
            float t = _ages[i] / _starLife;
            if (t >= 1f)
            {
                _ages[i] = -1f;
                _stars[i].enabled = false;
                continue;
            }
            // 0 → 大きく → 0 と山なりに大きさを変え、少し回す
            float scale = Mathf.Sin(t * Mathf.PI) * _sizes[i];
            _stars[i].transform.localScale = new Vector3(scale, scale, 1f);
            _stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, t * 45f);
            _stars[i].color = starColor;
        }

        if (_body != null)
        {
            float wave = (Mathf.Sin(Time.time * Mathf.PI * 2f / _shimmerPeriod) + 1f) * 0.5f;
            Color color = Color.Lerp(_baseColor, _baseColor * _shimmerColor, wave) * _visible;
            color.a = _baseColor.a;
            _body.color = color;
        }
    }

    /// <summary>
    /// 体に重なっている自機の光・弾の光から、今どれだけ明るく照らされているか（0〜1）を計算する。
    /// </summary>
    private float MeasureLight()
    {
        if (_bodyCollider == null || !_bodyCollider.enabled) return 0f;

        float best = 0f;
        Vector2 position = transform.position;
        _overlaps.Clear();
        _bodyCollider.Overlap(_filter, _overlaps);
        foreach (Collider2D other in _overlaps)
        {
            if (other == null || !other.enabled) continue;
            LightArea area = other.GetComponent<LightArea>();
            if (area == null) continue;
            if (area.Kind != LightKind.PlayerLight && area.Kind != LightKind.BulletLight) continue;

            best = Mathf.Max(best, LightAmount(other.GetComponent<Light2D>(), position));
        }
        return Mathf.Clamp01(best * _brightness);
    }

    /// <summary>
    /// 1 つの光が、その場所をどれだけ明るくしているか。中心から離れるほど・扇のふちに行くほど暗くなる。
    /// </summary>
    private float LightAmount(Light2D light, Vector2 position)
    {
        // 光の部品がなければ、範囲に入っているだけで明るいことにする
        if (light == null || !light.enabled) return 1f;
        if (light.lightType != Light2D.LightType.Point) return light.intensity;

        Vector2 toTarget = position - (Vector2)light.transform.position;
        float distance = toTarget.magnitude;

        // 中心からの距離で暗くする（内側の半径までは最大、外側の半径で 0）
        float outer = light.pointLightOuterRadius;
        float inner = Mathf.Min(light.pointLightInnerRadius, outer);
        float radial = outer > inner ? Mathf.InverseLerp(outer, inner, distance) : (distance <= outer ? 1f : 0f);

        // 扇形の光なら、向きのずれでも暗くする
        float angular = 1f;
        float outerAngle = light.pointLightOuterAngle;
        if (outerAngle < 360f && distance > 0.001f)
        {
            float innerAngle = Mathf.Min(light.pointLightInnerAngle, outerAngle);
            float angle = Vector2.Angle(light.transform.up, toTarget);
            angular = outerAngle > innerAngle
                ? Mathf.InverseLerp(outerAngle * 0.5f, innerAngle * 0.5f, angle)
                : (angle <= outerAngle * 0.5f ? 1f : 0f);
        }

        return Mathf.Pow(radial, _falloffPower) * angular * light.intensity;
    }

    /// <summary>
    /// 空いている星を 1 つ、ランダムな場所に出す。
    /// </summary>
    private void SpawnStar()
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            if (_ages[i] >= 0f) continue;
            // 親の大きさで割って、見た目の範囲・大きさをマスでそろえる
            Vector3 parentScale = transform.lossyScale;
            float sx = Mathf.Max(0.01f, Mathf.Abs(parentScale.x));
            float sy = Mathf.Max(0.01f, Mathf.Abs(parentScale.y));
            Vector2 offset = new Vector2(Random.Range(-_area.x, _area.x) / sx, Random.Range(-_area.y, _area.y) / sy);
            _stars[i].transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            _stars[i].transform.localScale = Vector3.zero;
            _sizes[i] = Random.Range(_starSize.x, _starSize.y) / sx;
            _ages[i] = 0f;
            _stars[i].enabled = true;
            return;
        }
    }

    /// <summary>
    /// 真ん中が明るい十字の星の絵を作る（1 マスの大きさ）。
    /// </summary>
    private static Sprite CreateStarSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        int center = size / 2;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Abs(x - center);
                int dy = Mathf.Abs(y - center);
                bool onCross = dx == 0 || dy == 0;
                bool core = dx <= 1 && dy <= 1;
                float alpha = core ? 1f : onCross ? 1f - (float)Mathf.Max(dx, dy) / (center + 1) : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
