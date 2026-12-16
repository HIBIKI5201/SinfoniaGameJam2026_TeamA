using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ボタンやスライダーに付けると、UI の効果音を鳴らす。
// ・カーソルが乗った（キーで選んだ／マウスを乗せた）→ カーソル移動の音
// ・決定した（クリック／決定キー）→ 決定の音（「戻る」ボタンならキャンセルの音）
// ・キャンセルキーを押した → キャンセルの音
// 1 個ずつ付けなくても、Canvas に UiSoundGroup を付ければ中のボタン全部に自動で付く。
[RequireComponent(typeof(Selectable))]
public class UiSound : MonoBehaviour,
    ISelectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler, ICancelHandler
{
    // 「戻る」「閉じる」のボタンはオンにする。決定したときにキャンセルの音を鳴らす
    [SerializeField] private bool _isCancelButton;

    // 画面を開いた直後の自動選択で、カーソル移動の音が鳴らないようにする時間（秒）
    private const float IgnoreSelectSeconds = 0.1f;

    // 同じ瞬間に音が重なって大きくならないようにする間隔（秒）
    private const float MinInterval = 0.05f;

    private Selectable _selectable;
    private float _enabledTime;

    /// <summary>
    /// 「戻る」ボタンかどうかを外から決める（UiSoundGroup が自動で付けたとき用）。
    /// </summary>
    public void SetCancelButton(bool isCancelButton)
    {
        _isCancelButton = isCancelButton;
    }

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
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
    /// 決定キーで押されたとき、決定の音を鳴らす。
    /// </summary>
    public void OnSubmit(BaseEventData eventData)
    {
        PlayDecide();
    }

    /// <summary>
    /// クリックされたとき、決定の音を鳴らす。
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        PlayDecide();
    }

    /// <summary>
    /// キャンセルキーが押されたとき、キャンセルの音を鳴らす。
    /// </summary>
    public void OnCancel(BaseEventData eventData)
    {
        LumenSound.PlaySe(SeType.UiCancel, MinInterval);
    }

    /// <summary>
    /// 押せる状態のときだけ、カーソル移動の音を鳴らす。
    /// </summary>
    private void PlayMove()
    {
        if (!_selectable.IsInteractable()) return;
        LumenSound.PlaySe(SeType.UiMove, MinInterval);
    }

    /// <summary>
    /// 押せる状態のときだけ、決定の音（「戻る」ボタンならキャンセルの音）を鳴らす。
    /// </summary>
    private void PlayDecide()
    {
        if (!_selectable.IsInteractable()) return;
        LumenSound.PlaySe(_isCancelButton ? SeType.UiCancel : SeType.UiDecide, MinInterval);
    }
}
