using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    [SerializeField] private float _speed = 10f;

    /// <summary>
    /// 弾を移動させ、画面外に出たか判定する。
    /// </summary>
    void Update()
    {
        // 弾を右方向へ移動させる
        transform.Translate(Vector3.right * _speed * Time.deltaTime);

        // 弾のワールド座標をビューポート座標に変換する
        // ビューポート座標は画面左下が(0, 0)、右上が(1, 1)
        Vector3 viewportPosition =
            Camera.main.WorldToViewportPoint(transform.position);

        // 弾が画面の外に出ているか判定する
        if (viewportPosition.x < 0f ||
            viewportPosition.x > 1f ||
            viewportPosition.y < 0f ||
            viewportPosition.y > 1f || 
            viewportPosition.z < 0f)
        {
            Destroy(gameObject);
        }
    }
}
