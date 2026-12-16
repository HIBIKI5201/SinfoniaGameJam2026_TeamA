using UnityEngine;

public class AlartState : MonoBehaviour
{
    public enum AletState
    {
        /// <summary>敵の状態、通常</summary>
        Normal,
        /// <summary>敵の状態、警戒</summary>
        Alert,
        /// <summary>敵の状態、発見</summary>
        Found
    }
}
