using UnityEngine;
using UnityEngine.Rendering.Universal;

// ボスの提灯 1 つ分。暖色の Light 2D をつけたり消したりする
// ボスの子に 6 つ置き、BossHealth の Lanterns に並べる
[RequireComponent(typeof(Light2D))]
public class BossLantern : MonoBehaviour
{
    // 同じ GameObject に付いている Light 2D
    private Light2D _light;

    // ついているか
    public bool IsLit { get; private set; } = true;

    private void Awake()
    {
        _light = GetComponent<Light2D>();
    }

    /// <summary>
    /// 提灯をつける・消す。
    /// </summary>
    public void SetLit(bool lit)
    {
        IsLit = lit;

        if (_light == null)
        {
            _light = GetComponent<Light2D>();
        }
        _light.enabled = lit;
    }
}
