
using UnityEngine;

public class ScrollController : MonoBehaviour
{
    [SerializeField] private float _scrollSpeed = 2f;

    private float _distance;
    private bool _isScrolling = true;

    /// <summary>現在のスクロール速度を取得する。</summary>
    public float ScrollSpeed => _scrollSpeed;

    /// <summary>現在までのスクロール進行距離を取得する。</summary>
    public float Distance => _distance;

    /// <summary>スクロール中かどうかを取得する。</summary>
    public bool IsScrolling => _isScrolling;

    void Update()
    {
        if (!_isScrolling)
        {
            return;
        }

        float movement = _scrollSpeed * Time.deltaTime;

        transform.position += Vector3.right * movement;

        _distance += movement;
    }

    /// <summary>スクロールを停止する。</summary>
    public void StopScroll()
    {
        _isScrolling = false;
    }

    /// <summary>スクロールを再開する。</summary>
    public void ResumeScroll()
    {
        _isScrolling = true;
    }
}
