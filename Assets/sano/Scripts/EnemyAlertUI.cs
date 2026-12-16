using UnityEngine;

public class EnemyAlertUI : MonoBehaviour
{
    [SerializeField] private GameObject _questionIcon;    // 「？」
    [SerializeField] private GameObject _exclamationIcon; // 「！」

    public void UpdateIcon(AwarenessState state)
    {
        _questionIcon.SetActive(state == AwarenessState.Suspicious);
        _exclamationIcon.SetActive(state == AwarenessState.Alerted);
    }
}
