
using UnityEngine;

public class PlayerBoundsLimiter : MonoBehaviour
{
    private Camera _mainCamera;
    private BoxCollider2D _collider;

    private const float BoundaryOffset = 0.01f;

    /// <summary>必要なコンポーネントを取得する。</summary>
    void Awake()
    {
        _mainCamera = Camera.main;
        _collider = GetComponent<BoxCollider2D>();
    }

    /// <summary>画面外へ向かう速度を制限する。</summary>
    public Vector2 ClampVelocity(
        Vector2 velocity,
        Vector2 scrollVelocity)
    {
        // プレイヤーと同じZ座標の平面を用意する
        Plane playerPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, transform.position.z)
        );

        Vector3[] viewportCorners =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(0f, 1f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 1f, 0f)
        };

        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;

        // カメラの表示範囲を取得する
        foreach (Vector3 corner in viewportCorners)
        {
            Ray ray = _mainCamera.ViewportPointToRay(corner);

            if (playerPlane.Raycast(ray, out float distance))
            {
                Vector3 point = ray.GetPoint(distance);

                minX = Mathf.Min(minX, point.x);
                maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y);
                maxY = Mathf.Max(maxY, point.y);
            }
        }

        // Colliderの半分の大きさだけ内側にする
        Bounds bounds = _collider.bounds;

        minX += bounds.extents.x;
        maxX -= bounds.extents.x;
        minY += bounds.extents.y;
        maxY -= bounds.extents.y;

        Vector2 position = GetComponent<Rigidbody2D>().position;

        // スクロール速度を除いた画面上の移動速度
        Vector2 screenVelocity = velocity - scrollVelocity;

        // 左右の画面端で外側へ向かう速度を止める
        if (position.x <= minX + BoundaryOffset &&
            screenVelocity.x < 0f)
        {
            velocity.x = scrollVelocity.x;
        }
        else if (position.x >= maxX - BoundaryOffset &&
                 screenVelocity.x > 0f)
        {
            velocity.x = scrollVelocity.x;
        }

        // 上下の画面端で外側へ向かう速度を止める
        if (position.y <= minY + BoundaryOffset &&
            velocity.y < 0f)
        {
            velocity.y = 0f;
        }
        else if (position.y >= maxY - BoundaryOffset &&
                 velocity.y > 0f)
        {
            velocity.y = 0f;
        }

        return velocity;
    }
}
