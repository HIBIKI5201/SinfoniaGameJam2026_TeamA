using UnityEngine;
using UnityEngine.Events;

public class EnemyLight : MonoBehaviour
{
    [SerializeField]LayerMask _targetLayers;
    [SerializeField] UnityEvent _onHit;
    void OnTriggerEnter2D(Collider2D other)
    {
        if ((_targetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        _onHit?.Invoke();
    }

    public void EnterLight()
    {
        Debug.Log("ライトにはいった！");

    }
}
