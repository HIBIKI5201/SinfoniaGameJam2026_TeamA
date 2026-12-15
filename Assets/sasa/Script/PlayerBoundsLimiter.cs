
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

    /// <summary>指定された移動先をカメラの表示範囲内に収める。</summary>
    public Vector2 ClampPosition(Vector2 targetPosition)
    {
        // Playerが存在するZ座標に移動平面を設定する
        Plane playerPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, transform.position.z)
        );

        // 画面四隅のワールド座標を取得する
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

        foreach (Vector3 corner in viewportCorners)
        {
            // 画面の角からカメラ方向へRayを飛ばす
            Ray ray = _mainCamera.ViewportPointToRay(corner);

            // RayとPlayerの移動平面との交点を取得する
            if (playerPlane.Raycast(ray, out float distance))
            {
                Vector3 point = ray.GetPoint(distance);

                minX = Mathf.Min(minX, point.x);
                maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y);
                maxY = Mathf.Max(maxY, point.y);
            }
        }

        // Colliderの半分の大きさを画面端からの余白にする
        Bounds bounds = _collider.bounds;

        minX += bounds.extents.x;
        maxX -= bounds.extents.x;
        minY += bounds.extents.y;
        maxY -= bounds.extents.y;

        // 移動先が画面外にならないように制限する
        targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
        targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);

        return targetPosition;
    }
}
