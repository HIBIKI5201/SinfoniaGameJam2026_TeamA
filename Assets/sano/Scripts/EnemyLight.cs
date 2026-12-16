using UnityEngine;
using UnityEngine.Events;

public class EnemyLight : MonoBehaviour
{
    [SerializeField]LayerMask _targetLayers;
    [SerializeField] EnemyAwearness _awareness;
    [SerializeField] UnityEvent _onHit;
    [SerializeField] UnityEvent _onExit;

    void Awake()
    {
        _awareness = GetComponentInParent<EnemyAwearness>();
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if ((_targetLayers.value & (1 << other.gameObject.layer)) == 0) return;
        EnterLight();


    }
    void OnTriggerExit2D(Collider2D other)
    {
        if ((_targetLayers.value & (1 << other.gameObject.layer)) == 0) return;
        ExitLight();
    }

    public void EnterLight()
    {
        Debug.Log("ライトにはいった！");
        _awareness.SetPlayerInSight(true);

    }
    public void ExitLight()
    {
        Debug.Log("ライトから出た！");
        _awareness?.SetPlayerInSight(false);
    }
}
