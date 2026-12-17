using System.Collections.Generic;
using UnityEngine;

// 潜水艇のライトの縁に、気づいた敵がいる方向だけ色の付いた弧を出す。？は黄、！は赤。
// 敵の方向と状態は EnemyAwarenessBoard から読む。敵が Normal に戻るか倒れたら弧は消える。
// 使い方：Player に付ける。弧の材質（Arc Material）に Sprite-Unlit-Default を入れると、暗闇でも見える。
public class LightEdgeIndicator : MonoBehaviour
{
    // 弧を出す円の半径を読むライト。空なら子から探す
    [SerializeField] private PlayerLightController _playerLight;

    // 弧の材質。Sprite-Unlit-Default を入れる（光の影響を受けず、暗闇でも見える）
    [SerializeField] private Material _arcMaterial;

    // 「？」の弧の色
    [SerializeField] private Color _suspiciousColor = new Color(1f, 0.82f, 0.25f);

    // 「！」の弧の色
    [SerializeField] private Color _alertedColor = new Color(1f, 0.3f, 0.37f);

    // 弧の開き具合（度）
    [SerializeField, Range(5f, 120f)] private float _arcAngle = 35f;

    // 弧の太さ
    [SerializeField] private float _arcWidth = 0.12f;

    // 弧をライトの縁からどれだけ内側に寄せるか。0 ならちょうど縁
    [SerializeField] private float _insetFromEdge = 0.05f;

    [Tooltip("ライトが扇形のときに弧を出す円の半径。扇形だと光の縁は一方向にしかないので、自機のまわりの小さな円に出す")]
    [SerializeField] private float _coneArcRadius = 1.3f;

    // 弧を何個の点でつなぐか。多いほどなめらか
    [SerializeField, Range(4, 64)] private int _segments = 16;

    // 弧を描く Sorting Layer と順番
    [SerializeField] private string _sortingLayerName = "Effect";
    [SerializeField] private int _sortingOrder = 0;

    // 使い回す弧（敵の数だけ増え、要らなくなったら隠す）
    private readonly List<LineRenderer> _arcs = new List<LineRenderer>();

    // 気づいている敵を受け取る入れ物（毎フレーム作らないように使い回す）
    private readonly List<KeyValuePair<Transform, AwarenessState>> _awareEnemies = new List<KeyValuePair<Transform, AwarenessState>>();

    private void Awake()
    {
        if (_playerLight == null)
        {
            _playerLight = GetComponentInChildren<PlayerLightController>();
        }
    }

    /// <summary>
    /// 自機と敵が動いたあとに、気づいている敵ごとに弧の向きと色を合わせる。
    /// </summary>
    private void LateUpdate()
    {
        EnemyAwarenessBoard.GetAwareEnemies(_awareEnemies);

        // 丸いライトなら縁に、扇形のライトなら自機のまわりの小さな円に出す
        float radius;
        if (_playerLight == null) radius = 3f;
        else if (_playerLight.IsCone) radius = _coneArcRadius;
        else radius = _playerLight.Radius - _insetFromEdge;
        Vector2 center = transform.position;

        for (int i = 0; i < _awareEnemies.Count; i++)
        {
            LineRenderer arc = GetArc(i);
            Vector2 toEnemy = (Vector2)_awareEnemies[i].Key.position - center;

            // 自機から見た敵の方向（度）。右が 0 度、反時計回りに増える
            float angle = Mathf.Atan2(toEnemy.y, toEnemy.x) * Mathf.Rad2Deg;

            Color color = _awareEnemies[i].Value == AwarenessState.Alerted ? _alertedColor : _suspiciousColor;
            DrawArc(arc, center, radius, angle, color);
            arc.enabled = true;
        }

        // 余った弧は隠す
        for (int i = _awareEnemies.Count; i < _arcs.Count; i++)
        {
            _arcs[i].enabled = false;
        }
    }

    /// <summary>
    /// i 番目の弧を返す。まだなければ作る。
    /// </summary>
    private LineRenderer GetArc(int index)
    {
        while (_arcs.Count <= index)
        {
            GameObject arcObject = new GameObject($"LightEdgeArc{_arcs.Count}");
            arcObject.transform.SetParent(transform, false);

            LineRenderer line = arcObject.AddComponent<LineRenderer>();
            // 自機の位置からの計算をそのまま使うので、ワールド座標で描く
            line.useWorldSpace = true;
            line.positionCount = _segments + 1;
            line.startWidth = _arcWidth;
            line.endWidth = _arcWidth;
            line.numCapVertices = 4;
            line.sortingLayerName = _sortingLayerName;
            line.sortingOrder = _sortingOrder;
            if (_arcMaterial != null)
            {
                line.sharedMaterial = _arcMaterial;
            }
            _arcs.Add(line);
        }
        return _arcs[index];
    }

    /// <summary>
    /// 中心から半径 radius の円の上に、centerAngle 度を真ん中にした弧を描く。
    /// </summary>
    private void DrawArc(LineRenderer line, Vector2 center, float radius, float centerAngle, Color color)
    {
        line.startColor = color;
        line.endColor = color;
        if (line.positionCount != _segments + 1)
        {
            line.positionCount = _segments + 1;
        }

        float start = centerAngle - _arcAngle * 0.5f;
        for (int i = 0; i <= _segments; i++)
        {
            float rad = (start + _arcAngle * i / _segments) * Mathf.Deg2Rad;
            Vector3 point = center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            line.SetPosition(i, point);
        }
    }

    /// <summary>
    /// 敵の気づき具合がまだなくても試せるように、Enemy レイヤーの物を全部「？」にする。プレイ中だけ使う。
    /// </summary>
    [ContextMenu("テスト：Enemy レイヤーの物を全部 ？ にする")]
    private void TestAllSuspicious() { TestSetAll(AwarenessState.Suspicious); }

    [ContextMenu("テスト：Enemy レイヤーの物を全部 ！ にする")]
    private void TestAllAlerted() { TestSetAll(AwarenessState.Alerted); }

    [ContextMenu("テスト：全部 Normal に戻す")]
    private void TestAllNormal() { TestSetAll(AwarenessState.Normal); }

    /// <summary>
    /// シーンにある Enemy レイヤーの Collider2D を持つ物を、全部同じ状態にする。テスト用。
    /// </summary>
    private void TestSetAll(AwarenessState state)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        foreach (Collider2D col in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (col.gameObject.layer == enemyLayer)
            {
                EnemyAwarenessBoard.SetState(col.transform, state);
            }
        }
    }
}
