using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ボスの怒りレベルが上がったときの演出
// 時間を止めて、画面を赤く光らせ、「怒り Lv.○」の文字を叩きつけるように出して揺らし、消えたら時間を戻す
// どこにも置かなくてよい。BossStealthCycle が BossAngerCutin.Play を呼ぶと、その場で画面を作って流し、終わったら消える
// 文字のフォントは TMP Settings の Default Font Asset（DotGothic16）が使われる
public class BossAngerCutin : MonoBehaviour
{
    // 文字が飛び込んでくる秒数
    private const float InSeconds = 0.18f;
    // 文字を見せたまま揺らす秒数
    private const float HoldSeconds = 1.1f;
    // 消えていく秒数
    private const float OutSeconds = 0.35f;

    // 画面の赤い光のいちばん濃いときの透明度
    private const float FlashAlpha = 0.45f;
    // 文字を見せている間の、画面の赤さ
    private const float HoldFlashAlpha = 0.18f;

    // 大きい文字・小さい文字の大きさ（画面の高さ 1080 のとき）
    private const float MainFontSize = 170f;
    private const float SubFontSize = 64f;

    // 文字の揺れの大きさ（画面の高さ 1080 のとき）
    private const float TextShake = 14f;

    // 画面の揺れの強さと長さ（GameFeel。時間が止まっていても揺れる）
    private const float CameraShake = 0.35f;
    private const float CameraShakeSeconds = 0.9f;

    private static readonly Color MainColor = new Color(1f, 0.25f, 0.2f, 1f);
    private static readonly Color SubColor = new Color(1f, 0.85f, 0.3f, 1f);
    private static readonly Color FlashColor = new Color(0.7f, 0f, 0f, 1f);

    // 今流れている演出（重なったら、前のを片づけてから新しいのを流す）
    private static BossAngerCutin _current;

    private Image _flash;
    private TextMeshProUGUI _main;
    private TextMeshProUGUI _sub;

    // 時間を止めたのがこの演出か（ポーズ中などは止めないし、戻さない）
    private bool _froze;

    /// <summary>
    /// 怒りレベルが上がった演出を流す。
    /// </summary>
    public static void Play(int level, Transform boss)
    {
        if (_current != null) _current.Finish();

        GameObject cutinObject = new GameObject("BossAngerCutin");
        _current = cutinObject.AddComponent<BossAngerCutin>();
        _current.Build(level);
        _current.StartCoroutine(_current.Run());
    }

    /// <summary>
    /// 画面いっぱいの赤い光と、2 行の文字を作る。
    /// </summary>
    private void Build(int level)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        // 画面いっぱいの赤い光
        GameObject flashObject = new GameObject("Flash");
        flashObject.transform.SetParent(transform, false);
        _flash = flashObject.AddComponent<Image>();
        _flash.raycastTarget = false;
        Stretch(_flash.rectTransform);
        _flash.color = WithAlpha(FlashColor, 0f);

        string levelText = level >= 5 ? "MAX" : level.ToString();
        _main = CreateText("Main", $"怒り Lv.{levelText}", MainFontSize, MainColor, new Vector2(0f, -10f));
        _sub = CreateText("Sub", level >= 5 ? "深海の主が 激昂した！" : "深海の主が 怒りはじめた…", SubFontSize, SubColor, new Vector2(0f, 130f));
    }

    /// <summary>
    /// 時間を止めて演出を流し、終わったら時間を戻して消える。時間が止まっていても動くように実時間で数える。
    /// </summary>
    private IEnumerator Run()
    {
        // ポーズ中などで、すでに時間が止まっていたら止めない（戻すのもポーズに任せる）
        if (Time.timeScale > 0f)
        {
            Time.timeScale = 0f;
            _froze = true;
        }

        GameFeel.Shake(CameraShake, CameraShakeSeconds);

        // 飛び込む：大きいところから叩きつけるように縮む
        float elapsed = 0f;
        while (elapsed < InSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / InSeconds);
            float eased = 1f - (1f - t) * (1f - t);

            SetTextScale(Mathf.Lerp(3f, 1f, eased));
            SetTextAlpha(t);
            _flash.color = WithAlpha(FlashColor, FlashAlpha * t);
            yield return null;
        }

        // 見せる：揺らしながら脈打たせ、赤い光は少しずつ引く
        elapsed = 0f;
        while (elapsed < HoldSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / HoldSeconds);

            float shake = TextShake * (1f - t);
            _main.rectTransform.anchoredPosition = new Vector2(0f, -10f) + Random.insideUnitCircle * shake;
            SetTextScale(1f + Mathf.Sin(elapsed * 18f) * 0.04f * (1f - t));
            _flash.color = WithAlpha(FlashColor, Mathf.Lerp(FlashAlpha, HoldFlashAlpha, t));
            yield return null;
        }

        // 消える：少し大きくなりながら薄くなる
        elapsed = 0f;
        while (elapsed < OutSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / OutSeconds);

            SetTextScale(Mathf.Lerp(1f, 1.25f, t));
            SetTextAlpha(1f - t);
            _flash.color = WithAlpha(FlashColor, HoldFlashAlpha * (1f - t));
            yield return null;
        }

        Finish();
    }

    /// <summary>
    /// 止めた時間を戻して消える。ポーズ中なら時間はポーズに任せる。
    /// </summary>
    private void Finish()
    {
        if (_froze && Mathf.Approximately(Time.timeScale, 0f) && !IsPaused())
        {
            Time.timeScale = 1f;
        }
        _froze = false;

        if (_current == this) _current = null;
        Destroy(gameObject);
    }

    /// <summary>
    /// ポーズ画面が開いているか。
    /// </summary>
    private static bool IsPaused()
    {
        PauseMenuController pause = FindAnyObjectByType<PauseMenuController>();
        return pause != null && pause.IsPaused;
    }

    /// <summary>
    /// 画面の真ん中に、ふちどり付きの太い文字を作る。
    /// </summary>
    private TextMeshProUGUI CreateText(string objectName, string content, float fontSize, Color color, Vector2 position)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(transform, false);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold | FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(40, 0, 0, 255);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1800f, fontSize * 1.4f);
        rect.anchoredPosition = position;
        return text;
    }

    /// <summary>
    /// 2 行の文字の大きさをそろえて変える。
    /// </summary>
    private void SetTextScale(float scale)
    {
        _main.rectTransform.localScale = Vector3.one * scale;
        _sub.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, scale, 0.5f);
    }

    /// <summary>
    /// 2 行の文字の透明度をそろえて変える。
    /// </summary>
    private void SetTextAlpha(float alpha)
    {
        _main.alpha = alpha;
        _sub.alpha = alpha;
    }

    /// <summary>
    /// 画面いっぱいに広げる。
    /// </summary>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// 色の透明度だけ変えたものを返す。
    /// </summary>
    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
