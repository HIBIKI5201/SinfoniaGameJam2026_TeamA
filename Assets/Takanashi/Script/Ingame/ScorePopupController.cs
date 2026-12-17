using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 敵を倒した位置に獲得点数を表示し、上へ浮かせながら消す。
/// Canvas上のUIとして描画するため、2Dライトが届かない暗闇でも見える。
/// </summary>
public class ScorePopupController : MonoBehaviour
{
    private const float FadeStartRatio = 0.55f;
    private const float PopupWidth = 560f;
    private const float PopupHeight = 96f;

    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _popupParent;
    [SerializeField] private TMP_FontAsset _fontAsset;
    [SerializeField] private float _displaySeconds = 0.9f;
    [SerializeField] private float _riseDistance = 72f;
    [SerializeField] private Vector2 _screenOffset = new Vector2(0f, 42f);
    [SerializeField] private float _fontSize = 38f;
    [SerializeField] private Color _normalColor = new Color(0.85f, 0.98f, 1f, 1f);
    [SerializeField] private Color _stealthColor = new Color(1f, 0.9f, 0.25f, 1f);
    [SerializeField] private Color _comboColor = new Color(1f, 0.55f, 0.15f, 1f);
    [SerializeField] private Color _closeColor = new Color(0.45f, 1f, 0.65f, 1f);
    [Tooltip("コンボの倍率がこの値のとき、数字がいちばん大きく・赤くなる（ScoreManager の最大倍率に合わせる）")]
    [SerializeField] private float _maxComboForEffect = 3f;
    [Tooltip("コンボがいちばん高いときの、数字の大きさの倍率")]
    [SerializeField] private float _maxComboFontScale = 1.7f;
    [Tooltip("コンボがいちばん高いときの数字の色")]
    [SerializeField] private Color _maxComboColor = new Color(1f, 0.25f, 0.2f, 1f);

    private void Awake()
    {
        if (_scoreManager == null)
        {
            Debug.LogError("ScorePopupControllerにScoreManagerが設定されていません。", this);
            enabled = false;
            return;
        }

        if (_canvas == null)
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        if (_canvas == null)
        {
            Debug.LogError("ScorePopupControllerにCanvasが設定されていません。", this);
            enabled = false;
            return;
        }

        if (_popupParent == null)
        {
            _popupParent = _canvas.GetComponent<RectTransform>();
        }
    }

    private void OnEnable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreAwarded += OnScoreAwarded;
        }
    }

    private void OnDisable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreAwarded -= OnScoreAwarded;
        }
    }

    /// <summary>
    /// 指定したワールド座標にスコアポップアップを表示する。
    /// </summary>
    /// <param name="points">獲得点数。</param>
    /// <param name="isStealth">ステルスキルかどうか。</param>
    /// <param name="stealthMultiplier">ステルスキルの倍率。</param>
    /// <param name="comboMultiplier">連続キルの倍率。</param>
    /// <param name="closeBonusScore">近距離ボーナス点。</param>
    /// <param name="worldPosition">敵が倒れたワールド座標。</param>
    public void ShowScorePopup(
        int points,
        bool isStealth,
        float stealthMultiplier,
        float comboMultiplier,
        int closeBonusScore,
        Vector2 worldPosition)
    {
        Camera eventCamera = GetEventCamera();
        // 敵の位置（ワールド座標）を画面の座標に直すのは、ゲームを映しているカメラで行う。
        // Screen Space - Overlay の Canvas では eventCamera が null になり、
        // null のまま変換するとワールド座標がそのまま画面の座標として扱われ、左下にずれてしまう。
        Camera worldCamera = Camera.main;
        Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(worldCamera, worldPosition);

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _popupParent,
                screenPosition,
                eventCamera,
                out Vector2 localPosition))
        {
            return;
        }

        localPosition += _screenOffset;
        localPosition = ClampToPopupParent(localPosition);

        CreatePopup(
            out RectTransform rectTransform,
            out CanvasGroup canvasGroup,
            out TextMeshProUGUI text);
        text.text = CreatePopupText(
            points,
            isStealth,
            stealthMultiplier,
            comboMultiplier,
            closeBonusScore);
        text.color = ChooseColor(isStealth, comboMultiplier, closeBonusScore);

        // コンボが続くほど、数字を大きく・色を強くする（爽快感）
        float comboLevel = Mathf.Clamp01((comboMultiplier - 1f) / Mathf.Max(_maxComboForEffect - 1f, 0.01f));
        text.fontSize = _fontSize * Mathf.Lerp(1f, _maxComboFontScale, comboLevel);
        if (!isStealth && comboMultiplier > 1.01f)
        {
            text.color = Color.Lerp(_comboColor, _maxComboColor, comboLevel);
        }
        rectTransform.anchoredPosition = localPosition;
        rectTransform.SetAsLastSibling();
        canvasGroup.alpha = 1f;

        StartCoroutine(AnimatePopup(rectTransform, canvasGroup, localPosition));
    }

    private void OnScoreAwarded(
        int points,
        bool isStealth,
        float stealthMultiplier,
        float comboMultiplier,
        int closeBonusScore,
        Vector2 worldPosition)
    {
        ShowScorePopup(
            points,
            isStealth,
            stealthMultiplier,
            comboMultiplier,
            closeBonusScore,
            worldPosition);
    }

    private IEnumerator AnimatePopup(
        RectTransform rectTransform,
        CanvasGroup canvasGroup,
        Vector2 startPosition)
    {
        float elapsedSeconds = 0f;

        while (elapsedSeconds < _displaySeconds)
        {
            elapsedSeconds += Time.deltaTime;
            float progress = _displaySeconds > 0f
                ? Mathf.Clamp01(elapsedSeconds / _displaySeconds)
                : 1f;

            // 最初は速く、終わりに向けてゆっくり上がる動きにする。
            float easedProgress = 1f - (1f - progress) * (1f - progress);
            rectTransform.anchoredPosition =
                startPosition + Vector2.up * (_riseDistance * easedProgress);
            canvasGroup.alpha = progress < FadeStartRatio
                ? 1f
                : 1f - (progress - FadeStartRatio) / (1f - FadeStartRatio);

            yield return null;
        }

        Destroy(rectTransform.gameObject);
    }

    private Camera GetEventCamera()
    {
        if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return _canvas.worldCamera != null ? _canvas.worldCamera : Camera.main;
    }

    private Vector2 ClampToPopupParent(Vector2 localPosition)
    {
        Rect parentRect = _popupParent.rect;

        // 親が全画面でない場合は、無理に端へ寄せず敵の位置を優先する。
        if (parentRect.width > PopupWidth)
        {
            localPosition.x = Mathf.Clamp(
                localPosition.x,
                parentRect.xMin + PopupWidth * 0.5f,
                parentRect.xMax - PopupWidth * 0.5f);
        }

        if (parentRect.height > PopupHeight)
        {
            localPosition.y = Mathf.Clamp(
                localPosition.y,
                parentRect.yMin + PopupHeight * 0.5f,
                parentRect.yMax - PopupHeight * 0.5f);
        }

        return localPosition;
    }

    private void CreatePopup(
        out RectTransform rectTransform,
        out CanvasGroup canvasGroup,
        out TextMeshProUGUI text)
    {
        GameObject popupObject = new GameObject(
            "ScorePopup",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(TextMeshProUGUI),
            typeof(Shadow));

        rectTransform = popupObject.GetComponent<RectTransform>();
        rectTransform.SetParent(_popupParent, false);
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = new Vector2(PopupWidth, PopupHeight);

        text = popupObject.GetComponent<TextMeshProUGUI>();
        if (_fontAsset != null)
        {
            text.font = _fontAsset;
        }

        text.fontSize = _fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        // 暗い背景でも文字の輪郭が分かるよう、黒い影を付ける。
        Shadow shadow = popupObject.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -2f);
        shadow.useGraphicAlpha = true;

        canvasGroup = popupObject.GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private string CreatePopupText(
        int points,
        bool isStealth,
        float stealthMultiplier,
        float comboMultiplier,
        int closeBonusScore)
    {
        string label = string.Empty;

        if (isStealth)
        {
            label = $"STEALTH ×{FormatMultiplier(stealthMultiplier)}";
        }

        if (comboMultiplier > 1.01f)
        {
            if (label.Length > 0)
            {
                label += "  ";
            }

            label += $"COMBO ×{FormatMultiplier(comboMultiplier)}";
        }

        if (closeBonusScore > 0)
        {
            if (label.Length > 0)
            {
                label += "  ";
            }

            label += $"CLOSE +{closeBonusScore}";
        }

        string text = $"<b>+{points}</b>";
        if (label.Length > 0)
        {
            text += $"\n<size=65%>{label}</size>";
        }

        return text;
    }

    private Color ChooseColor(bool isStealth, float comboMultiplier, int closeBonusScore)
    {
        if (isStealth)
        {
            return _stealthColor;
        }

        if (comboMultiplier > 1.01f)
        {
            return _comboColor;
        }

        return closeBonusScore > 0 ? _closeColor : _normalColor;
    }

    private string FormatMultiplier(float multiplier)
    {
        return Mathf.Approximately(multiplier, Mathf.Round(multiplier))
            ? Mathf.RoundToInt(multiplier).ToString()
            : multiplier.ToString("0.0");
    }
}
