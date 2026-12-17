using UnityEngine;

// ドット絵のコマを順番に切り替えてパラパラアニメにする。
// Animator を作らなくても、スプライトを並べるだけで動く。
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    [SerializeField, Tooltip("絵を出す SpriteRenderer。空なら同じオブジェクトのものを使う")] private SpriteRenderer _renderer;
    [SerializeField, Tooltip("順番に出すコマ。上から順に切り替わる")] private Sprite[] _frames;
    [SerializeField, Tooltip("1 秒に何コマ進むか")] private float _framesPerSecond = 6f;
    [SerializeField, Tooltip("オンにすると、敵ごとに始まるコマをずらす（みんな同じ動きにならない）")] private bool _randomStart = true;

    private float _time;

    /// <summary>
    /// 参照をそろえて、始まりのコマを決める
    /// </summary>
    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        if (_randomStart && _framesPerSecond > 0f)
        {
            _time = Random.Range(0f, _frames.Length / _framesPerSecond);
        }

        ApplyFrame();
    }

    /// <summary>
    /// 時間を進めて、今のコマを出す
    /// </summary>
    private void Update()
    {
        _time += Time.deltaTime;
        ApplyFrame();
    }

    /// <summary>
    /// 経過時間から今のコマを選んで SpriteRenderer に入れる
    /// </summary>
    private void ApplyFrame()
    {
        if (_renderer == null || _frames == null || _frames.Length == 0)
        {
            return;
        }

        int index = Mathf.FloorToInt(_time * _framesPerSecond) % _frames.Length;
        _renderer.sprite = _frames[index];
    }
}
