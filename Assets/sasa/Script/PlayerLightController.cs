
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 潜水艇のライトに関する情報を管理する。
/// </summary>
[RequireComponent(typeof(Light2D))]
public class PlayerLightController : MonoBehaviour
{
    // 同じGameObjectに付いているLight 2D
    private Light2D _light;

    /// <summary>
    /// ライトの外側の半径を取得する。
    /// </summary>
    public float Radius => _light.pointLightOuterRadius;

    private void Awake()
    {
        // Light 2Dを取得する
        _light = GetComponent<Light2D>();
    }
}
