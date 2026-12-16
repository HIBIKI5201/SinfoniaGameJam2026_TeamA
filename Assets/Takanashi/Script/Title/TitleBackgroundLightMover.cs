using UnityEngine;

/// <summary>
/// タイトル画面の背景にある潜水艇やライトを、ゆっくり漂わせる。
/// 動かしたいオブジェクトの親に付けて使う。
/// </summary>
public class TitleBackgroundLightMover : MonoBehaviour
{
    [SerializeField] private Vector2 _moveRange = new Vector2(1.2f, 0.35f);
    [SerializeField] private float _moveSpeed = 0.35f;
    [SerializeField] private float _verticalMoveSpeedRatio = 0.7f;

    private Vector3 _startPosition;

    private void Awake()
    {
        _startPosition = transform.position;
    }

    private void Update()
    {
        float time = Time.time;

        // 横と縦で周期を少し変えると、単純な円運動ではなく漂っているように見える。
        Vector3 offset = new Vector3(
            Mathf.Sin(time * _moveSpeed) * _moveRange.x,
            Mathf.Sin(time * _moveSpeed * _verticalMoveSpeedRatio) * _moveRange.y,
            0f);

        transform.position = _startPosition + offset;
    }
}
