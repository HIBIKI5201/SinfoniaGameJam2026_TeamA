using System.Collections.Generic;
using UnityEngine;

// シーンに置いた敵を、画面の右端に近づくまで止めておき、近づいたら動き始めさせる部品。
// 付ける人：敵を並べる人（村田）。敵のプレハブかシーンに置いた敵に付けるだけでよい。敵のスクリプトは書き換えない。
// 止めている間は、敵のスクリプトをオフにし、Rigidbody2D を物理から外す（絵は見えたまま）。
// 動き始めたあと、画面の左の外に出たら消す。
// 他のスクリプトより先に止めたいので、早めに動く順番にしている。
[DefaultExecutionOrder(-1000)]
public class ScrollSpawnGate : MonoBehaviour
{
    // 画面の右端からどれだけ手前（右）に来たら動き始めるか（マス）
    [SerializeField] private float _startMargin = 1.5f;
    // 画面の左端からどれだけ外（左）に出たら消すか（マス）
    [SerializeField] private float _despawnMargin = 3f;
    // 止めておくスクリプト。空なら、この敵と子に付いている自作のスクリプトを全部止める
    [SerializeField] private List<MonoBehaviour> _waitingScripts = new List<MonoBehaviour>();

    // 止めている Rigidbody2D と、止める前に物理に入っていたか
    private readonly List<Rigidbody2D> _bodies = new List<Rigidbody2D>();
    private readonly List<bool> _bodiesSimulated = new List<bool>();
    // 止める前にオンだったスクリプト（オンに戻すのはこれだけ）
    private readonly List<MonoBehaviour> _pausedScripts = new List<MonoBehaviour>();

    private Camera _camera;
    private bool _isStarted;

    // もう動き始めたか
    public bool IsStarted => _isStarted;

    private void Awake()
    {
        _camera = Camera.main;
        Pause();
    }

    private void Update()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
            if (_camera == null) return;
        }

        GetScreenEdges(out float left, out float right);
        float x = transform.position.x;

        if (!_isStarted)
        {
            if (x <= right + _startMargin) Begin();
            return;
        }

        if (x < left - _despawnMargin)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 今カメラに映っている範囲の、左端と右端の x を求める。
    /// </summary>
    private void GetScreenEdges(out float left, out float right)
    {
        // 横の半分の幅 = 縦の半分の高さ × 画面の横長さ
        float halfWidth = _camera.orthographicSize * _camera.aspect;
        float center = _camera.transform.position.x;
        left = center - halfWidth;
        right = center + halfWidth;
    }

    /// <summary>
    /// 敵のスクリプトと Rigidbody2D を止める。
    /// </summary>
    private void Pause()
    {
        if (_waitingScripts.Count == 0)
        {
            foreach (MonoBehaviour script in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (IsOwnScript(script)) _waitingScripts.Add(script);
            }
        }

        foreach (MonoBehaviour script in _waitingScripts)
        {
            if (script == null || script == this || !script.enabled) continue;
            script.enabled = false;
            _pausedScripts.Add(script);
        }

        foreach (Rigidbody2D body in GetComponentsInChildren<Rigidbody2D>(true))
        {
            _bodies.Add(body);
            _bodiesSimulated.Add(body.simulated);
            body.simulated = false;
        }
    }

    /// <summary>
    /// 止めていたものを元に戻して、敵を動き始めさせる。
    /// </summary>
    private void Begin()
    {
        _isStarted = true;

        for (int i = 0; i < _bodies.Count; i++)
        {
            if (_bodies[i] != null) _bodies[i].simulated = _bodiesSimulated[i];
        }

        foreach (MonoBehaviour script in _pausedScripts)
        {
            if (script != null) script.enabled = true;
        }
    }

    /// <summary>
    /// チームが書いたスクリプトかどうか。Unity の部品（Light2D など）は止めない。
    /// </summary>
    private bool IsOwnScript(MonoBehaviour script)
    {
        if (script == null || script == this) return false;
        string space = script.GetType().Namespace;
        if (string.IsNullOrEmpty(space)) return true;
        return !space.StartsWith("UnityEngine") && !space.StartsWith("TMPro") && !space.StartsWith("Unity.");
    }

    private void OnDrawGizmosSelected()
    {
        // 画面の右端がこの線（敵から左に余裕分）まで来たら動き始める
        Gizmos.color = Color.yellow;
        Vector3 p = transform.position;
        Gizmos.DrawLine(p + Vector3.up, p + Vector3.down);
        Gizmos.DrawLine(p + new Vector3(-_startMargin, 1f, 0f), p + new Vector3(-_startMargin, -1f, 0f));
    }
}
