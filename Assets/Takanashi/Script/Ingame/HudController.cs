using TMPro;
using UnityEngine;

/// <summary>
/// プレイ中の残機・合計スコア・連続キル倍率を表示し、
/// ボス戦タイムはボス戦が始まったときに表示する。
/// 残機・合計スコア・倍率はイベントで受け取り、
/// ボス戦タイムは表示が変わる百分の一秒だけ更新する。
/// </summary>
public class HudController : MonoBehaviour
{
    private const float HiddenComboMultiplier = 1f;

    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private BossTimeScore _bossTimeScore;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _comboMultiplierText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private GameObject _timeRoot;
    [SerializeField] private TMP_Text _livesText;

    [Tooltip("残機を読む自機。空ならシーンから自動で探す。自機の Initial Lives を変えると、表示もそれに合わせて変わる")]
    [SerializeField] private PlayerLife _playerLife;

    [Tooltip("自機が見つからなかったときだけ使う残機の初期値")]
    [SerializeField] private int _initialLives = 3;

    private int _currentLives;
    private int _lastDisplayedCentiseconds = -1;
    private bool _isBossTimeVisible;

    private void Awake()
    {
        if (_scoreManager == null || _bossTimeScore == null || _scoreText == null ||
            _comboMultiplierText == null || _timeText == null || _livesText == null)
        {
            Debug.LogError("HudControllerの参照がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        _currentLives = Mathf.Max(_initialLives, 0);

        if (_timeRoot != null &&
            (_timeRoot == gameObject || transform.IsChildOf(_timeRoot.transform)))
        {
            // HUD自身を隠すとボス戦開始イベントを受け取れなくなるため、指定を無効にする。
            Debug.LogError("Time RootにはHudController自身やその親を指定しないでください。", this);
            _timeRoot = null;
        }

        if (_timeText.gameObject == gameObject)
        {
            Debug.LogError("Time TextはHudControllerとは別のオブジェクトに付けてください。", this);
        }

        // 道中はタイムを隠し、すでにボス戦が始まっている場合だけ表示する。
        SetBossTimeVisible(_bossTimeScore.HasStarted);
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
        GameEvents.OnBossStarted += OnBossStarted;

        // HUDがボス戦の途中で有効化された場合も、タイムを表示する。
        if (_bossTimeScore != null && _bossTimeScore.HasStarted)
        {
            SetBossTimeVisible(true);
        }
    }

    private void Start()
    {
        // 購読前に決まっていた初期値も、開始時に一度だけ表示へ反映する。
        RefreshScore(_scoreManager.Score);
        RefreshComboMultiplier(_scoreManager.ComboMultiplier);

        // 自機の残機（Initial Lives）を初期値にする。自機の Awake で決まった後なので、ここで読む
        if (_playerLife == null)
        {
            _playerLife = FindAnyObjectByType<PlayerLife>();
        }
        if (_playerLife != null)
        {
            _currentLives = _playerLife.CurrentLives;
        }
        RefreshLives();
        SetBossTimeVisible(_bossTimeScore.HasStarted);
    }

    private void Update()
    {
        if (_isBossTimeVisible)
        {
            RefreshTime();
        }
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
        GameEvents.OnBossStarted -= OnBossStarted;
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

    private void OnBossStarted()
    {
        // ボス戦が始まった瞬間に、00:00.00からタイムを表示する。
        SetBossTimeVisible(true);
    }

    private void RefreshScore(int totalScore)
    {
        // ScoreManagerから受け取る値は、敵撃破分とボスのタイムボーナスを
        // 合わせた現在の合計スコアである。
        _scoreText.text = "Score: " + totalScore.ToString();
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

    private void SetBossTimeVisible(bool isVisible)
    {
        _isBossTimeVisible = isVisible;

        // 見出しと数字をまとめた親が指定されていれば、まとめて表示・非表示にする。
        if (_timeRoot != null)
        {
            _timeRoot.SetActive(isVisible);
        }

        if (_timeText.gameObject != gameObject)
        {
            _timeText.gameObject.SetActive(isVisible);
        }

        if (isVisible)
        {
            _lastDisplayedCentiseconds = -1;
            RefreshTime();
        }
    }

    private void RefreshTime()
    {
        int elapsedCentiseconds = Mathf.FloorToInt(_bossTimeScore.ElapsedSeconds * 100f);

        // 表示される百分の一秒が変わったときだけTextMeshProを書き換える。
        if (elapsedCentiseconds == _lastDisplayedCentiseconds)
        {
            return;
        }

        _lastDisplayedCentiseconds = elapsedCentiseconds;
        int minutes = elapsedCentiseconds / 6000;
        int seconds = elapsedCentiseconds / 100 % 60;
        int centiseconds = elapsedCentiseconds % 100;
        _timeText.text = $"{minutes:00}:{seconds:00}.{centiseconds:00}";
    }

    private void RefreshLives()
    {
        // 残機アイコンを並べる代わりに、「×3」のように数字で表示する。
        _livesText.text = $"×{_currentLives}";
    }
}
