using UnityEngine;
using UnityEngine.Events;

public class BulletLight : MonoBehaviour
{
    [SerializeField] LayerMask _targetLayers;
    [SerializeField] UnityEvent _onHit;
    void OnTriggerEnter2D(Collider2D other)
    {
        if ((_targetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        _onHit?.Invoke();
    }

    public void EnterLight()
    {
        Debug.Log("ライトにはいった！");
        //ここに敵が警戒するプログラムを書く
    }
}
