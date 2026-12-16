using UnityEngine;

// 試し用の敵の動き。左へまっすぐ泳ぐだけ。ScrollSpawnGate の確認に使う。
// 本番の敵の動きは佐野くんのスクリプトに置き換える。
[RequireComponent(typeof(Rigidbody2D))]
public class TestEnemyMover : MonoBehaviour
{
    // 左へ進む速さ（1 秒に何マス）
    [SerializeField] private float _speed = 2f;

    private Rigidbody2D _body;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (_body != null) _body.linearVelocity = Vector2.left * _speed;
    }

    private void FixedUpdate()
    {
        _body.linearVelocity = Vector2.left * _speed;
    }

    private void OnDisable()
    {
        if (_body != null) _body.linearVelocity = Vector2.zero;
    }
}
