using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ステージの距離の目安を、シーンビューにだけ描く（ゲーム画面には出ない）
// 敵を置くときに「何秒あたりで出るか」を見ながら並べるためのもの
public class StageGuide : MonoBehaviour
{
    // スクロールの速さ（ScrollController の _scrollSpeed と同じ値にする）
    [SerializeField] private float _scrollSpeed = 2f;
    // ボス戦が始まる x
    [SerializeField] private float _bossX = 300f;
    // 画面の高さの半分（カメラの Size と同じ）
    [SerializeField] private float _screenHalfHeight = 5f;
    // 画面の幅の半分（16:9 なら Size × 16 / 9）
    [SerializeField] private float _screenHalfWidth = 8.89f;
    // 太い目盛りを何秒ごとに引くか
    [SerializeField] private float _majorSeconds = 10f;
    // 細い目盛りを何秒ごとに引くか
    [SerializeField] private float _minorSeconds = 5f;

#if UNITY_EDITOR
    /// <summary>
    /// シーンビューに、画面の上下・秒数の目盛り・スタートとボスの位置を描く。
    /// </summary>
    private void OnDrawGizmos()
    {
        Vector3 origin = transform.position;
        float top = origin.y + _screenHalfHeight;
        float bottom = origin.y - _screenHalfHeight;
        float endX = origin.x + _bossX;

        // 画面の上下（自機が動ける範囲）
        Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
        Gizmos.DrawLine(new Vector3(origin.x, top), new Vector3(endX, top));
        Gizmos.DrawLine(new Vector3(origin.x, bottom), new Vector3(endX, bottom));

        // 最初に映る画面の枠
        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.5f);
        Gizmos.DrawWireCube(origin, new Vector3(_screenHalfWidth * 2f, _screenHalfHeight * 2f));

        // 秒数の目盛り
        float totalSeconds = _bossX / _scrollSpeed;
        for (float sec = _minorSeconds; sec < totalSeconds; sec += _minorSeconds)
        {
            float x = origin.x + sec * _scrollSpeed;
            bool major = Mathf.Approximately(sec % _majorSeconds, 0f);
            Gizmos.color = major ? new Color(0.4f, 0.8f, 1f, 0.6f) : new Color(0.4f, 0.8f, 1f, 0.2f);
            Gizmos.DrawLine(new Vector3(x, top), new Vector3(x, bottom));

            if (major)
            {
                DrawLabel(new Vector3(x, top + 0.6f), $"{FormatTime(sec)}\nx={x - origin.x:0}", new Color(0.6f, 0.9f, 1f));
            }
        }

        // スタートとボス
        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.9f);
        Gizmos.DrawLine(new Vector3(origin.x, top + 1f), new Vector3(origin.x, bottom - 1f));
        DrawLabel(new Vector3(origin.x, top + 0.6f), "START\nx=0", new Color(0.5f, 1f, 0.5f));

        Gizmos.color = new Color(1f, 0.35f, 0.35f, 0.9f);
        Gizmos.DrawLine(new Vector3(endX, top + 1f), new Vector3(endX, bottom - 1f));
        DrawLabel(new Vector3(endX, top + 0.6f), $"BOSS {FormatTime(totalSeconds)}\nx={_bossX:0}", new Color(1f, 0.5f, 0.5f));
    }

    /// <summary>
    /// 秒数を「分:秒」の文字にする。
    /// </summary>
    private static string FormatTime(float seconds)
    {
        int s = Mathf.RoundToInt(seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    /// <summary>
    /// シーンビューに色付きの文字を描く。
    /// </summary>
    private static void DrawLabel(Vector3 position, string text, Color color)
    {
        var style = new GUIStyle(EditorStyles.boldLabel);
        style.normal.textColor = color;
        style.alignment = TextAnchor.LowerCenter;
        Handles.Label(position, text, style);
    }
#endif
}
