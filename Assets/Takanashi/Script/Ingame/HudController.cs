using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// プレイ中の残機・スコア・連続キル倍率を表示する。
/// 値の変化はイベントで受け取り、毎フレーム調べには行かない。
/// </summary>
public class HudController : MonoBehaviour
{
    private const float HiddenComboMultiplier = 1f;

    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _comboMultiplierText;
    [SerializeField] private Image[] _lifeIcons;
    [SerializeField] private int _initialLives = 3;

    private int _currentLives;

    private void Awake()
    {
        if (_scoreManager == null || _scoreText == null ||
            _comboMultiplierText == null || _lifeIcons == null ||
            _lifeIcons.Length == 0)
        {
            Debug.LogError("HudControllerの参照がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        if (_initialLives > _lifeIcons.Length)
        {
            Debug.LogError("初期残機が残機アイコンの数より多く設定されています。", this);
        }

        _currentLives = Mathf.Clamp(_initialLives, 0, _lifeIcons.Length);
    }

    private void OnEnable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreChanged += RefreshScore;
            _scoreManager.OnComboMultiplierChanged += RefreshComboMultiplier;
        }

        GameEvents.OnPlayerHit += OnPlayerHit;
        GameEvents.OnPlayerDied += OnPlayerDied;
    }

    private void Start()
    {
        // 購読前に決まっていた初期値も、開始時に一度だけ表示へ反映する。
        RefreshScore(_scoreManager.Score);
        RefreshComboMultiplier(_scoreManager.ComboMultiplier);
        RefreshLives();
    }

    private void OnDisable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreChanged -= RefreshScore;
            _scoreManager.OnComboMultiplierChanged -= RefreshComboMultiplier;
        }

        GameEvents.OnPlayerHit -= OnPlayerHit;
        GameEvents.OnPlayerDied -= OnPlayerDied;
    }

    private void OnPlayerHit()
    {
        // OnPlayerHitには残機数が含まれないため、HUD側で被弾回数を数える。
        _currentLives = Mathf.Max(_currentLives - 1, 0);
        RefreshLives();
    }

    private void OnPlayerDied()
    {
        _currentLives = 0;
        RefreshLives();
    }

    private void RefreshScore(int score)
    {
        _scoreText.text = score.ToString();
    }

    private void RefreshComboMultiplier(float multiplier)
    {
        bool isVisible = multiplier > HiddenComboMultiplier;
        _comboMultiplierText.gameObject.SetActive(isVisible);

        if (isVisible)
        {
            _comboMultiplierText.text = $"×{multiplier:0.#}";
        }
    }

    private void RefreshLives()
    {
        for (int i = 0; i < _lifeIcons.Length; i++)
        {
            if (_lifeIcons[i] != null)
            {
                _lifeIcons[i].gameObject.SetActive(i < _currentLives);
            }
        }
    }
}
