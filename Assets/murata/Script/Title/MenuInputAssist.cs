using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// メニュー画面の操作を足す
// ・Space キーでも、選んでいるボタンを押せるようにする（Enter・W/S・矢印キーは EventSystem がもともと受け付けている）
// ・マウスをボタンに乗せたら、そのボタンを選んだことにする（キーとマウスのどちらで動かしても、光るボタンがそろう）
// タイトルやリザルトなど、メニューのあるシーンの空の GameObject に付ける
public class MenuInputAssist : MonoBehaviour
{
    [Tooltip("Space キーで、選んでいるボタンを押せるようにする")]
    [SerializeField] private bool _submitWithSpace = true;

    [Tooltip("マウスをボタンに乗せたら、そのボタンを選ぶ")]
    [SerializeField] private bool _selectOnHover = true;

    // マウスの下にある UI（毎回作らないように使い回す）
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();

    private PointerEventData _pointer;

    /// <summary>
    /// Space キーとマウスの位置を見て、ボタンを押す・選ぶ。
    /// </summary>
    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        if (_submitWithSpace && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy)
            {
                Selectable selectable = selected.GetComponent<Selectable>();
                if (selectable == null || selectable.IsInteractable())
                {
                    ExecuteEvents.Execute(selected, new BaseEventData(eventSystem), ExecuteEvents.submitHandler);
                }
            }
        }

        if (_selectOnHover && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f)
        {
            Selectable hovered = FindHovered(eventSystem, Mouse.current.position.ReadValue());
            if (hovered != null && hovered.IsInteractable() && eventSystem.currentSelectedGameObject != hovered.gameObject)
            {
                hovered.Select();
            }
        }
    }

    /// <summary>
    /// マウスの下にある、押せる UI を探す。
    /// </summary>
    private Selectable FindHovered(EventSystem eventSystem, Vector2 screenPosition)
    {
        if (_pointer == null) _pointer = new PointerEventData(eventSystem);
        _pointer.position = screenPosition;
        _hits.Clear();
        eventSystem.RaycastAll(_pointer, _hits);
        foreach (RaycastResult hit in _hits)
        {
            if (hit.gameObject == null) continue;
            Selectable selectable = hit.gameObject.GetComponentInParent<Selectable>();
            if (selectable != null) return selectable;
        }
        return null;
    }
}
