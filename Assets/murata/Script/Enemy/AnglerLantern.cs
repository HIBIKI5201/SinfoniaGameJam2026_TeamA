using UnityEngine;

// チョウチンアンコウの提灯の光。自機が入ると、ゲージを飛ばして一発で「！」にする
// 提灯の子どもの GameObject（Layer：LightArea）に付ける。同じ所に Light 2D・Collider2D（Is Trigger）・LightArea（Kind：Lantern）を付ける
// 光の範囲は Collider2D の大きさで決まるので、Light 2D の半径と同じにしておく
[RequireComponent(typeof(Collider2D))]
public class AnglerLantern : MonoBehaviour
{
    [Tooltip("「！」にする敵の気づき具合。空なら親から探す")]
    [SerializeField] private EnemyAwearness _awareness;

    // 光の範囲
    private Collider2D _area;

    // 自機の体の当たり判定（自機のライトの範囲ではなく、体が入ったかを調べる）
    private Collider2D _playerBody;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _area = GetComponent<Collider2D>();
        if (_awareness == null) _awareness = GetComponentInParent<EnemyAwearness>();
    }

    /// <summary>
    /// 自機の体が光の範囲に入っていたら「！」にする。
    /// </summary>
    private void FixedUpdate()
    {
        if (_awareness == null || !_area.enabled) return;
        if (_awareness.CurrentState == AwarenessState.Alerted) return;

        if (_playerBody == null)
        {
            _playerBody = FindPlayerBody();
            if (_playerBody == null) return;
        }

        if (_area.IsTouching(_playerBody))
        {
            _awareness.ForceAlert();
        }
    }

    /// <summary>
    /// 自機（PlayerLife）の、トリガーではない当たり判定を探す。
    /// </summary>
    private static Collider2D FindPlayerBody()
    {
        PlayerLife player = FindFirstObjectByType<PlayerLife>();
        if (player == null) return null;

        foreach (Collider2D collider in player.GetComponentsInChildren<Collider2D>())
        {
            if (!collider.isTrigger) return collider;
        }
        return null;
    }
}
