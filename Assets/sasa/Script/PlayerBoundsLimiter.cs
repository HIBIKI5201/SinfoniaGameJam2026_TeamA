
using UnityEngine;

public class PlayerBoundsLimiter : MonoBehaviour
{
    private Camera _mainCamera;
    private BoxCollider2D _collider;

    /// <summary>必要なコンポーネントを取得する。</summary>
    void Awake()
    {
        _mainCamera = Camera.main;
        _collider = GetComponent<BoxCollider2D>();
    }

    /// <summary>カメラの表示範囲内にプレイヤーの位置を制限する。</summary>
    public Vector2 ClampPosition(Vector2 position)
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

        // カメラの表示範囲をワールド座標で取得する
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

        // Colliderの半分の大きさだけ内側に余白を取る
        Bounds bounds = _collider.bounds;

        minX += bounds.extents.x;
        maxX -= bounds.extents.x;
        minY += bounds.extents.y;
        maxY -= bounds.extents.y;

        // 画面範囲内に位置を収める
        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        return position;
    }
}
