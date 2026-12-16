using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 画面の縁の色で、今の危なさを知らせる。
// 道中：今いる敵の中で一番危ない状態で 黒（誰も気づいていない）→ 黄（？）→ 赤で点滅（！）。
//       敵の状態は EnemyAwarenessBoard から読む（敵が SetState で入れる）。
// ボス戦：ボスの怒りレベル 1〜5 で 黄 → 赤。Lv5 は点滅。
// 画面の一番上（Screen Space - Overlay の Canvas）に、縁だけ色の付いた絵を 1 枚重ねて描く。
// Vignette は元の絵の色に掛け算するので真っ黒な所に色が乗らないが、こちらは上から塗るので暗闇でも色が見える。
// 使い方：シーンの空のオブジェクトに付けるだけ。Canvas と縁の絵はこのスクリプトが作る。
public class ScreenEdgeColor : MonoBehaviour
{
    [Header("道中（敵の気づき具合）")]
    // 誰も気づいていないときの縁の色
    [SerializeField] private Color _normalColor = Color.black;

    // 「？」のときの縁の色
    [SerializeField] private Color _suspiciousColor = new Color(1f, 0.82f, 0.25f);

    // 「！」のときの縁の色
    [SerializeField] private Color _alertedColor = new Color(1f, 0.3f, 0.37f);

    [Header("ボス戦（怒りレベル 1〜5 の順）")]
    // 怒りレベルごとの縁の色。0 番が Lv1、4 番が Lv5
    // 透明（A を 0）にしたレベルは、縁を出さずに通常のとき（暗いまま）と同じ見た目にする
    [SerializeField] private Color[] _angerColors =
    {
        new Color(1f, 0.82f, 0.25f, 0f),  // Lv1：出さない（12/16 決定：ボス戦の始まりは暗いまま）
        new Color(1f, 0.69f, 0.24f),  // Lv2：黄みの橙
        new Color(1f, 0.54f, 0.24f),  // Lv3：橙
        new Color(1f, 0.42f, 0.27f),  // Lv4：赤みの橙
        new Color(1f, 0.3f, 0.37f),   // Lv5：赤
    };

    [Header("縁の形と濃さ")]
    // 縁の色がかかる幅（画面の高さに対する割合）。大きいほど太い。プレイ中に変えてもすぐ反映される
    [SerializeField, Range(0.02f, 0.5f)] private float _edgeWidth = 0.18f;

    // 縁の色の消え方。大きいほど端にぎゅっと寄る。プレイ中に変えてもすぐ反映される
    [SerializeField, Range(0.5f, 4f)] private float _edgeFalloff = 1.8f;

    // 黒のとき（誰も気づいていない）の縁の濃さ
    [SerializeField, Range(0f, 1f)] private float _normalIntensity = 0.6f;

    // 色が付いているときの縁の濃さ
    [SerializeField, Range(0f, 1f)] private float _warningIntensity = 0.55f;

    // 縁の Canvas の描く順番。HUD より下に置きたいときは HUD の Canvas より小さくする
    [SerializeField] private int _canvasSortingOrder = 10;

    [Header("点滅")]
    // 点滅するときに一番薄くなる濃さ
    [SerializeField, Range(0f, 1f)] private float _blinkMinIntensity = 0.15f;

    // 「？」（黄）のときに 1 秒に何回点滅するか。遅めにする
    [SerializeField] private float _slowBlinksPerSecond = 0.8f;

    // 「！」（赤）とボスの怒り Lv5 のときに 1 秒に何回点滅するか。早めにする
    [SerializeField] private float _fastBlinksPerSecond = 3f;

    // 色の変わり方の速さ。大きいほどすぐ変わる
    [SerializeField] private float _colorChangeSpeed = 6f;

    // 縁の絵の大きさ（ピクセル）。画面いっぱいに引き伸ばして使う
    private const int TextureWidth = 320;
    private const int TextureHeight = 180;

    // 画面に重ねる縁の絵
    private RawImage _edgeImage;

    // スクリプトで作った縁の絵。消えるときに一緒に片付ける
    private Texture2D _edgeTexture;

    // 縁の絵を作ったときの幅と消え方。Inspector で変わったら作り直すために覚えておく
    private float _builtEdgeWidth;
    private float _builtEdgeFalloff;

    // 今の縁の色と濃さ（なめらかに近づけるために覚えておく）
    private Color _currentColor;
    private float _currentIntensity;

    // 気づいている敵を受け取る入れ物（毎フレーム作らないように使い回す）
    private readonly List<KeyValuePair<Transform, AwarenessState>> _awareEnemies = new List<KeyValuePair<Transform, AwarenessState>>();

    // テスト用メニューで選んだ状態。null のときは本番どおり敵の状態から決める
    private AwarenessState? _testAwareness;

    // ボス戦中か。ボス戦中は敵の状態ではなく怒りレベルで色を決める
    private bool _isBossBattle;

    // 今の怒りレベル（1〜5）
    private int _angerLevel = 1;

    private void Awake()
    {
        _currentColor = _normalColor;
        _currentIntensity = _normalIntensity;
        CreateEdgeImage();
    }

    private void OnEnable()
    {
        GameEvents.OnBossStarted += HandleBossStarted;
        GameEvents.OnBossAngerChanged += HandleBossAngerChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnBossStarted -= HandleBossStarted;
        GameEvents.OnBossAngerChanged -= HandleBossAngerChanged;
    }

    private void OnDestroy()
    {
        if (_edgeTexture != null)
        {
            Destroy(_edgeTexture);
        }
    }

    /// <summary>
    /// 今の状態に合わせて、縁の色と濃さを毎フレーム近づける。点滅するときは濃さを波のように変える。
    /// </summary>
    private void Update()
    {
        if (_edgeImage == null) return;

        // 幅か消え方が Inspector で変わっていたら、縁の絵を描き直す
        if (_edgeWidth != _builtEdgeWidth || _edgeFalloff != _builtEdgeFalloff)
        {
            DrawEdgeTexture(_edgeTexture);
        }

        GetTarget(out Color targetColor, out float targetIntensity, out float blinksPerSecond);

        float t = 1f - Mathf.Exp(-_colorChangeSpeed * Time.deltaTime);
        _currentColor = Color.Lerp(_currentColor, targetColor, t);
        _currentIntensity = Mathf.Lerp(_currentIntensity, targetIntensity, t);

        float intensity = _currentIntensity;
        if (blinksPerSecond > 0f)
        {
            // 0〜1 を行ったり来たりする値で、濃さを薄い〜濃いに揺らす
            float wave = Mathf.PingPong(Time.time * blinksPerSecond * 2f, 1f);
            intensity = Mathf.Lerp(_blinkMinIntensity, _currentIntensity, wave);
        }

        // 絵の透明度（縁の形）に、この濃さを掛けて描く
        Color color = _currentColor;
        color.a = intensity;
        _edgeImage.color = color;
    }

    /// <summary>
    /// 今の状態から、目指す色・濃さ・1 秒に何回点滅するか（0 なら点滅しない）を決める。
    /// </summary>
    private void GetTarget(out Color color, out float intensity, out float blinksPerSecond)
    {
        if (_isBossBattle && _angerColors.Length > 0)
        {
            int index = Mathf.Clamp(_angerLevel - 1, 0, _angerColors.Length - 1);
            color = _angerColors[index];

            // 透明にしたレベルは縁を出さない。通常のとき（暗いまま）と同じにする
            if (color.a <= 0f)
            {
                color = _normalColor;
                intensity = _normalIntensity;
                blinksPerSecond = 0f;
                return;
            }

            intensity = _warningIntensity;
            // 一番上の怒りレベル（Lv5）だけ、早めに点滅させる
            blinksPerSecond = index == _angerColors.Length - 1 ? _fastBlinksPerSecond : 0f;
            return;
        }

        switch (GetMostDangerousState())
        {
            case AwarenessState.Suspicious:
                color = _suspiciousColor;
                intensity = _warningIntensity;
                blinksPerSecond = _slowBlinksPerSecond;
                break;
            case AwarenessState.Alerted:
                color = _alertedColor;
                intensity = _warningIntensity;
                blinksPerSecond = _fastBlinksPerSecond;
                break;
            default:
                color = _normalColor;
                intensity = _normalIntensity;
                blinksPerSecond = 0f;
                break;
        }
    }

    /// <summary>
    /// 画面の一番上に描く Canvas と、縁だけ色の付いた絵を作る。
    /// </summary>
    private void CreateEdgeImage()
    {
        // 縁専用の Canvas。Screen Space - Overlay はポストプロセスのあと、画面の一番上に描かれる
        GameObject canvasObject = new GameObject("ScreenEdgeCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = _canvasSortingOrder;

        // 画面いっぱいに広げた絵
        GameObject imageObject = new GameObject("ScreenEdge");
        imageObject.transform.SetParent(canvasObject.transform, false);
        _edgeImage = imageObject.AddComponent<RawImage>();
        // クリックなどを邪魔しないように、マウスの当たり判定を切る
        _edgeImage.raycastTarget = false;

        RectTransform rect = _edgeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _edgeTexture = CreateEdgeTexture();
        _edgeImage.texture = _edgeTexture;
        _edgeImage.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, _currentIntensity);
    }

    /// <summary>
    /// 縁の絵を入れるテクスチャを作り、中身を描く。色は RawImage の color で付ける。
    /// </summary>
    private Texture2D CreateEdgeTexture()
    {
        Texture2D texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        DrawEdgeTexture(texture);
        return texture;
    }

    /// <summary>
    /// 真ん中が透明で、縁に向かって白が濃くなる絵を、今の幅と消え方で texture に描く。
    /// </summary>
    private void DrawEdgeTexture(Texture2D texture)
    {
        _builtEdgeWidth = _edgeWidth;
        _builtEdgeFalloff = _edgeFalloff;

        // 横の幅も縦と同じ太さに見えるように、横は画面の縦横比を掛ける
        float aspect = (float)TextureWidth / TextureHeight;
        Color32[] pixels = new Color32[TextureWidth * TextureHeight];

        for (int y = 0; y < TextureHeight; y++)
        {
            for (int x = 0; x < TextureWidth; x++)
            {
                float u = (x + 0.5f) / TextureWidth;
                float v = (y + 0.5f) / TextureHeight;

                // 一番近い画面の端までの距離（画面の高さを 1 とした長さ）
                float toSide = Mathf.Min(u, 1f - u) * aspect;
                float toTopBottom = Mathf.Min(v, 1f - v);
                float distance = Mathf.Min(toSide, toTopBottom);

                // 端で 1、_edgeWidth より内側で 0 になる
                float edge = Mathf.Clamp01(1f - distance / _edgeWidth);
                float alpha = Mathf.Pow(edge, _edgeFalloff);

                pixels[y * TextureWidth + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
    }

    /// <summary>
    /// 今いる敵の中で一番危ない状態を返す（！ ＞ ？ ＞ 誰も気づいていない）。倒れた敵は数えない。
    /// </summary>
    private AwarenessState GetMostDangerousState()
    {
        if (_testAwareness.HasValue) return _testAwareness.Value;

        EnemyAwarenessBoard.GetAwareEnemies(_awareEnemies);

        AwarenessState most = AwarenessState.Normal;
        foreach (KeyValuePair<Transform, AwarenessState> pair in _awareEnemies)
        {
            // 一人でも「！」がいれば、それより危ない状態はないのでそこで決まり
            if (pair.Value == AwarenessState.Alerted) return AwarenessState.Alerted;
            if (pair.Value == AwarenessState.Suspicious) most = AwarenessState.Suspicious;
        }
        return most;
    }

    /// <summary>
    /// ボス戦が始まったら、怒りレベル 1 の色に切り替える。
    /// </summary>
    private void HandleBossStarted()
    {
        _isBossBattle = true;
        _angerLevel = 1;
    }

    /// <summary>
    /// ボスの怒りレベルが変わったら、その色に切り替える。
    /// </summary>
    private void HandleBossAngerChanged(int level)
    {
        _isBossBattle = true;
        _angerLevel = level;
    }

    /// <summary>
    /// 敵やボスがまだなくても試せるように、Inspector の右上の︙から状態を変える。プレイ中だけ使う。
    /// </summary>
    // ？・！のテストは、敵の状態の代わりに使うだけ。ボス戦中に押しても縁の色は変わらない
    [ContextMenu("テスト：誰も気づいていない")]
    private void TestNormal() { _testAwareness = AwarenessState.Normal; }

    [ContextMenu("テスト：？")]
    private void TestSuspicious() { _testAwareness = AwarenessState.Suspicious; }

    [ContextMenu("テスト：！")]
    private void TestAlerted() { _testAwareness = AwarenessState.Alerted; }

    [ContextMenu("テスト：本番の敵の状態に戻す")]
    private void TestUseRealEnemies() { _testAwareness = null; }

    [ContextMenu("テスト：ボス戦をやめて道中に戻す")]
    private void TestBackToStage() { _isBossBattle = false; }

    [ContextMenu("テスト：ボスの怒りレベルを 1 上げる")]
    private void TestAngerUp()
    {
        if (!_isBossBattle) HandleBossStarted();
        else HandleBossAngerChanged(Mathf.Min(_angerLevel + 1, 5));
    }
}
