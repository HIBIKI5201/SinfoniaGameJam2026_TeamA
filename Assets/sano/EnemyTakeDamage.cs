using UnityEngine;

public class EnemyTakeDamage : MonoBehaviour , IDamageable
{
    /// <summary> 敵ヒットポイント</summary>
    [SerializeField] int _hp = 100;
    /// <summary> 敵に入るダメージが上がる距離の境目</summary>
    [SerializeField]float _maxBonusRange = 10f;
    /// <summary>近づいたときのダメージ倍率</summary>
    [SerializeField] float _maxMultipiler = 2f;
    public void TakeDamage(int damage, Vector2 from)
    {
        float distance = Vector2.Distance(from,transform.position);
        //距離が近いほどダメージが上がる
        float closeness = Mathf.Clamp01(1f  - (distance/_maxBonusRange));
        float multipiler = Mathf.Lerp(1f,_maxMultipiler, closeness);
        int finalDamage = Mathf.RoundToInt(damage * multipiler);

        _hp -= finalDamage;
        if(_hp <= 0)
        {
            
        }
    }
    
}
