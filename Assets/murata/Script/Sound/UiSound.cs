using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ボタンやスライダーに付けると、UI の効果音を鳴らす。
// ・カーソルが乗った（キーで選んだ／マウスを乗せた）→ カーソル移動の音
// ・ボタンを押した（クリック／決定キー）→ 決定の音（「もどる」「とじる」ボタンならキャンセルの音）
// ・キャンセルキー（Esc）を押した → キャンセルの音
// 1 個ずつ付けなくてもよい。UiSoundAuto が、どのシーンのボタンにも自動で付ける。
[RequireComponent(typeof(Selectable))]
public class UiSound : MonoBehaviour,
    ISelectHandler, IPointerEnterHandler, ICancelHandler
{
    // 「戻る」「閉じる」のボタンはオンにする。決定したときにキャンセルの音を鳴らす
    [SerializeField] private bool _isCancelButton;

    // オンにすると、ボタンの文字（「もどる」「とじる」など）を見てキャンセルの音にするか決める
    [SerializeField] private bool _detectCancelByLabel;

    // 「戻る」ボタンとして扱う文字（ボタンの文字がこのどれかと同じとき）
    private static readonly string[] CancelLabels = { "もどる", "とじる", "戻る", "閉じる", "キャンセル", "Back", "Close", "Cancel" };

    // 画面を開いた直後の自動選択で、カーソル移動の音が鳴らないようにする時間（秒）
    private const float IgnoreSelectSeconds = 0.1f;

    // 同じ瞬間に音が重なって大きくならないようにする間隔（秒）。ほかのスクリプトが同じ音を鳴らしたときも重ならない
    public const float MinInterval = 0.1f;

    private Selectable _selectable;
    private float _enabledTime;

    /// <summary>
    /// 「戻る」ボタンかどうかを外から決める（UiSoundGroup が自動で付けたとき用）。
    /// </summary>
    public void SetCancelButton(bool isCancelButton)
    {
        _isCancelButton = isCancelButton;
    }

    /// <summary>
    /// ボタンの文字を見て「戻る」ボタンか決めるようにする（UiSoundAuto が自動で付けたとき用）。
    /// </summary>
    public void SetDetectCancelByLabel(bool detect)
    {
        _detectCancelByLabel = detect;
    }

    /// <summary>
    /// ボタンなら、押されたときに音を鳴らすように登録する。
    /// </summary>
    private void Awake()
    {
        _selectable = GetComponent<Selectable>();

        // 押したあとにパネルが閉じて自分が隠れても鳴るように、クリックの知らせ（onClick）で鳴らす
        if (_selectable is Button button) button.onClick.AddListener(PlayDecide);
    }

    private void OnEnable()
    {
        _enabledTime = Time.unscaledTime;
    }

    /// <summary>
    /// キーやパッドでこのボタンが選ばれたとき、カーソル移動の音を鳴らす。
    /// </summary>
    public void OnSelect(BaseEventData eventData)
    {
        // 画面を開いた直後の自動選択では鳴らさない
        if (Time.unscaledTime - _enabledTime < IgnoreSelectSeconds) return;
        PlayMove();
    }

    /// <summary>
    /// マウスが乗ったとき、カーソル移動の音を鳴らす。
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        PlayMove();
    }

    /// <summary>
    /// キャンセルキーが押されたとき、キャンセルの音を鳴らす。
    /// </summary>
    public void OnCancel(BaseEventData eventData)
    {
        if (!IsVisible()) return;
        LumenSound.PlaySe(SeType.UiCancel, MinInterval);
    }

    /// <summary>
    /// 押せる状態のときだけ、カーソル移動の音を鳴らす。
    /// </summary>
    private void PlayMove()
    {
        if (!_selectable.IsInteractable() || !IsVisible()) return;
        LumenSound.PlaySe(SeType.UiMove, MinInterval);
    }

    /// <summary>
    /// 決定の音（「戻る」ボタンならキャンセルの音）を鳴らす。
    /// </summary>
    private void PlayDecide()
    {
        if (!IsVisible()) return;
        LumenSound.PlaySe(IsCancel() ? SeType.UiCancel : SeType.UiDecide, MinInterval);
    }

    /// <summary>
    /// ボタンが画面に見えているか。親の CanvasGroup で半分より薄くしてあるとき（出てくる前など）は見えていないとする。
    /// </summary>
    private bool IsVisible()
    {
        float alpha = 1f;
        Transform current = transform;
        while (current != null)
        {
            CanvasGroup group = current.GetComponent<CanvasGroup>();
            if (group != null)
            {
                alpha *= group.alpha;
                if (group.ignoreParentGroups) break;
            }
            current = current.parent;
        }
        return alpha >= 0.5f;
    }

    /// <summary>
    /// 「戻る」ボタンかどうか。文字で決める設定なら、今のボタンの文字を見る。
    /// </summary>
    private bool IsCancel()
    {
        if (_isCancelButton || !_detectCancelByLabel) return _isCancelButton;

        TMP_Text label = GetComponentInChildren<TMP_Text>(true);
        if (label == null) return false;
        string text = label.text.Trim();
        foreach (string word in CancelLabels)
        {
            if (string.Equals(text, word, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
}
