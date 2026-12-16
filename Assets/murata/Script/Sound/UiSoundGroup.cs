using UnityEngine;
using UnityEngine.UI;

// Canvas（または UI のまとまりの一番上）に付けると、中のボタンやスライダー全部に UiSound を自動で付ける。
// 名前に「戻る」「Back」「Close」などが入っているボタンは、決定したときにキャンセルの音が鳴る。
public class UiSoundGroup : MonoBehaviour
{
    // この言葉が名前に入っているボタンは「戻る」ボタンとして扱う（大文字・小文字は区別しない）
    [SerializeField] private string[] _cancelNameWords = { "戻る", "閉じる", "Back", "Close", "Cancel" };

    private void Awake()
    {
        // 非表示のボタンにも付けておく（あとで開くメニューの分）
        Selectable[] selectables = GetComponentsInChildren<Selectable>(true);
        foreach (Selectable selectable in selectables)
        {
            // 自分で付けてあるボタンは、その設定を優先する
            if (selectable.GetComponent<UiSound>() != null) continue;

            UiSound sound = selectable.gameObject.AddComponent<UiSound>();
            sound.SetCancelButton(IsCancelName(selectable.gameObject.name));
        }
    }

    /// <summary>
    /// 名前が「戻る」ボタンらしいかどうかを調べる。
    /// </summary>
    private bool IsCancelName(string objectName)
    {
        foreach (string word in _cancelNameWords)
        {
            if (objectName.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }
}
