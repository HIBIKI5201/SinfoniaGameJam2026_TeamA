using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// すべてのシーンの TextMeshPro の「！」「？」だけを、別のフォント（Noto Sans JP）で出す
// 文字そのものは変えず、表示するときだけ <font="..."> で囲む。シーンや Prefab に置く必要はない
// 入力欄（TMP_InputField）の文字は、カーソルがずれるのでさわらない
public static class PunctuationFont
{
    private static PunctuationFontSettings _settings;
    private static Preprocessor _preprocessor;

    // 次のフレームで設定する文字（描きなおしの最中には変えられないため）
    private static readonly List<TMP_Text> _pending = new List<TMP_Text>();

    /// <summary>
    /// 設定を読み、文字が描かれるたびに知らせてもらうように登録する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        _settings = Resources.Load<PunctuationFontSettings>("PunctuationFontSettings");
        if (_settings == null || _settings.Font == null || string.IsNullOrEmpty(_settings.Characters)) return;

        // <font="名前"> で見つけられるように、フォントを登録する
        MaterialReferenceManager.AddFontAsset(_settings.Font);
        _preprocessor = new Preprocessor(_settings.Font.name, _settings.Characters);

        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);

        GameObject runner = new GameObject("PunctuationFont");
        Object.DontDestroyOnLoad(runner);
        runner.hideFlags = HideFlags.HideInHierarchy;
        runner.AddComponent<Runner>();
    }

    /// <summary>
    /// 文字が描かれたとき、まだ設定していない文字なら、次のフレームで設定する。
    /// </summary>
    private static void OnTextChanged(Object changed)
    {
        if (!(changed is TMP_Text text) || text.textPreprocessor != null) return;
        if (_pending.Contains(text)) return;
        _pending.Add(text);
    }

    /// <summary>
    /// たまっている文字に、記号をつつむ処理をつけて描きなおす。
    /// </summary>
    private static void Flush()
    {
        if (_pending.Count == 0) return;
        foreach (TMP_Text text in _pending)
        {
            if (text == null || text.textPreprocessor != null) continue;
            if (text.GetComponentInParent<TMP_InputField>(true) != null) continue;
            text.textPreprocessor = _preprocessor;
            text.havePropertiesChanged = true;
            text.SetAllDirty();
        }
        _pending.Clear();
    }

    // 毎フレーム Flush を呼ぶだけの部品
    private class Runner : MonoBehaviour
    {
        /// <summary>
        /// たまっている文字を処理する。
        /// </summary>
        private void LateUpdate()
        {
            Flush();
        }
    }

    // 「！」「？」を <font="..."> でつつむ（タグの中はさわらない）
    private class Preprocessor : ITextPreprocessor
    {
        private readonly string _open;
        private readonly string _characters;
        private readonly StringBuilder _builder = new StringBuilder();

        public Preprocessor(string fontName, string characters)
        {
            _open = $"<font=\"{fontName}\">";
            _characters = characters;
        }

        /// <summary>
        /// 表示する前の文字を受け取り、記号だけフォントを変えた文字を返す。
        /// </summary>
        public string PreprocessText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOfAny(_characters.ToCharArray()) < 0) return text;

            _builder.Clear();
            bool inTag = false;
            foreach (char c in text)
            {
                if (c == '<') inTag = true;
                if (!inTag && _characters.IndexOf(c) >= 0)
                {
                    _builder.Append(_open).Append(c).Append("</font>");
                }
                else
                {
                    _builder.Append(c);
                }
                if (c == '>') inTag = false;
            }
            return _builder.ToString();
        }
    }
}
