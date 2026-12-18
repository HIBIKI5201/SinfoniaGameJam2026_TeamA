using TMPro;
using UnityEngine;

// 「！」「？」だけ別のフォントにする設定
// Resources フォルダの「PunctuationFontSettings」を読む。PunctuationFont が使う
[CreateAssetMenu(fileName = "PunctuationFontSettings", menuName = "LUMEN/Punctuation Font Settings")]
public class PunctuationFontSettings : ScriptableObject
{
    [Tooltip("記号に使うフォント（Noto Sans JP の SDF）")]
    [SerializeField] private TMP_FontAsset _font;

    [Tooltip("このフォントにする文字")]
    [SerializeField] private string _characters = "!?！？";

    public TMP_FontAsset Font => _font;
    public string Characters => _characters;
}
