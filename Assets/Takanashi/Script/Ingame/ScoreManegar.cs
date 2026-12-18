using System;
using UnityEngine;

/// <summary>
/// 1ステージ分のスコア・倒した敵の数・ステルスキル数・連続キルの倍率を管理する。
/// 敵が倒れたイベントをGameEventsから受け取り、点数を加算する。
/// ステージのシーンに1つ置き、ステージ開始時に初期状態へ戻る。
/// </summary>
public class ScoreManager : MonoBehaviour
{
    private const int SkeletonFishScore = 100;
    private const int AnglerfishScore = 300;
    private const int GoldFishScore = 1000;
    private const float DefaultComboMultiplier = 1f;

    [SerializeField] private float _comboWindowSeconds = 3f;
    [SerializeField] private float _comboMultiplierStep = 0.5f;
    [SerializeField] private float _maxComboMultiplier = 3f;
    [SerializeField] private float _stealthMultiplier = 2f;
    [SerializeField] private float _closeBonusMaxDistance = 10f;
    [SerializeField] private float _closeBonusFullDistance = 2f;
    [SerializeField] private float _maxCloseBonusRate = 0.5f;

    private int _score;
    private int _enemyKillCount;
    private int _stealthKillCount;
    private float _comboMultiplier = DefaultComboMultiplier;
    private float _highestComboMultiplier = DefaultComboMultiplier;
    private float _comboExpireTime;
    private bool _hasCombo;

    /// <summary>スコアが変わったときに呼ばれる。HUDが受け取る。</summary>
    public event Action<int> OnScoreChanged;

    /// <summary>連続キルの倍率が変わったときに呼ばれる。HUDが受け取る。</summary>
    public event Action<float> OnComboMultiplierChanged;

    /// <summary>
    /// 敵撃破で点数が入ったときに呼ばれる。スコアポップアップが受け取る。
    /// 引数は、獲得点数、ステルスキルかどうか、ステルス倍率、連続キル倍率、
    /// 近距離ボーナス点、敵が倒れた位置。
    /// </summary>
    public event Action<int, bool, float, float, int, Vector2> OnScoreAwarded;

    /// <summary>現在の合計スコア。</summary>
    public int Score => _score;

    /// <summary>倒した雑魚敵の数。ボスは含まない。</summary>
    public int EnemyKillCount => _enemyKillCount;

    /// <summary>ステルスキルで倒した雑魚敵の数。</summary>
    public int StealthKillCount => _stealthKillCount;

    /// <summary>現在の連続キル倍率。</summary>
    public float ComboMultiplier => _comboMultiplier;

    /// <summary>このステージで記録した最大の連続キル倍率。</summary>
    public float HighestComboMultiplier => _highestComboMultiplier;

    private void OnEnable()
    {
        GameEvents.OnEnemyKilled += OnEnemyKilled;
    }

    private void Start()
    {
        // ステージが始まるたびに、前のステージの点数を持ち越さない。
        ResetScore();
    }

    private void Update()
    {
        if (!_hasCombo || Time.time < _comboExpireTime)
        {
            return;
        }

        // 猶予時間内に次の敵を倒せなかったら、倍率を×1へ戻す。
        _hasCombo = false;
        SetComboMultiplier(DefaultComboMultiplier);
    }

    private void OnDisable()
    {
        GameEvents.OnEnemyKilled -= OnEnemyKilled;
    }

    /// <summary>
    /// スコアへ点数を足す。ボスのタイム得点など、敵撃破以外の加算にも使う。
    /// </summary>
    /// <param name="points">足す点数。</param>
    public void AddScore(int points)
    {
        if (points <= 0)
        {
            return;
        }

        _score += points;
        OnScoreChanged?.Invoke(_score);

    }

    /// <summary>
    /// スコア・撃破数・ステルスキル数・連続キル倍率を初期状態へ戻す。
    /// ステージ開始時に呼ぶ。
    /// </summary>
    public void ResetScore()
    {
        _score = 0;
        _enemyKillCount = 0;
        _stealthKillCount = 0;
        _highestComboMultiplier = DefaultComboMultiplier;
        _hasCombo = false;
        SetComboMultiplier(DefaultComboMultiplier);
        OnScoreChanged?.Invoke(_score);
    }

    private void OnEnemyKilled(EnemyType type, bool isStealth, Vector2 position)
    {
        _enemyKillCount++;

        if (isStealth)
        {
            _stealthKillCount++;
        }

        if (_hasCombo && Time.time < _comboExpireTime)
        {
            // 猶予時間内に次を倒したので、この撃破から倍率を上げる。
            float nextMultiplier = Mathf.Min(
                _comboMultiplier + _comboMultiplierStep,
                _maxComboMultiplier);
            SetComboMultiplier(nextMultiplier);
        }
        else
        {
            SetComboMultiplier(DefaultComboMultiplier);
        }

        _hasCombo = true;
        _comboExpireTime = Time.time + _comboWindowSeconds;

        int baseScore = GetBaseScore(type);
        float stealthMultiplier = isStealth ? _stealthMultiplier : 1f;
        int closeBonusScore = CalculateCloseBonusScore(baseScore, position);
        int points = Mathf.RoundToInt(baseScore * _comboMultiplier * stealthMultiplier)
            + closeBonusScore;
        AddScore(points);

        if (points > 0)
        {
            OnScoreAwarded?.Invoke(
                points,
                isStealth,
                stealthMultiplier,
                _comboMultiplier,
                closeBonusScore,
                position);
        }
    }

    private int CalculateCloseBonusScore(int baseScore, Vector2 enemyPosition)
    {
        if (baseScore <= 0 || _maxCloseBonusRate <= 0f ||
            _closeBonusMaxDistance <= _closeBonusFullDistance)
        {
            return 0;
        }

        // 近距離ダメージと同じ考え方で、自機と敵が近いほど追加点を増やす。
        float distance = Vector2.Distance(PlayerLocator.Position, enemyPosition);
        float closeness = 1f - Mathf.InverseLerp(
            _closeBonusFullDistance,
            _closeBonusMaxDistance,
            distance);
        return Mathf.RoundToInt(baseScore * _maxCloseBonusRate * closeness);
    }

    private int GetBaseScore(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.SkeletonFish:
                return SkeletonFishScore;
            case EnemyType.Anglerfish:
                return AnglerfishScore;
            case EnemyType.GoldFish:
                return GoldFishScore;
            default:
                Debug.LogError($"未対応の敵の種類です: {type}", this);
                return 0;
        }
    }

    private void SetComboMultiplier(float multiplier)
    {
        if (Mathf.Approximately(_comboMultiplier, multiplier))
        {
            return;
        }

        _comboMultiplier = multiplier;

        if (_comboMultiplier > _highestComboMultiplier)
        {
            _highestComboMultiplier = _comboMultiplier;
        }

        OnComboMultiplierChanged?.Invoke(_comboMultiplier);
    }
}
