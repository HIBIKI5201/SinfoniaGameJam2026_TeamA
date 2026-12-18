using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// プレイ中の自機の HP・合計スコア・連続キル倍率を表示し、
/// ボス戦タイムはボス戦が始まったときに表示する。
/// HP は自機（PlayerLife）から、合計スコア・倍率はイベントで受け取り、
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

    [Tooltip("HP を読む自機。空ならシーンから自動で探す")]
    [SerializeField] private PlayerLife _playerLife;

    [Tooltip("HP バーの中身の Image（絵を入れておく）。HP の割合に合わせて左から減る。空ならバーは出さず、文字だけで HP を出す")]
    [SerializeField] private Image _hpFillImage;

    [Tooltip("回復したときに、HP の文字が一瞬この色になる")]
    [SerializeField] private Color _healFlashColor = new Color(0.4f, 1f, 0.5f, 1f);

    [Tooltip("回復したときに色が戻るまでの秒数")]
    [SerializeField] private float _healFlashSeconds = 0.6f;

    private int _currentHp;
    private int _maxHp = 1;
    private Color _livesTextColor;
    private float _healFlashLeft;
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

        _livesTextColor = _livesText.color;

        // HP バーは、左から減るように切り取って表示する
        if (_hpFillImage != null)
        {
            _hpFillImage.type = Image.Type.Filled;
            _hpFillImage.fillMethod = Image.FillMethod.Horizontal;
            _hpFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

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

        // 自機の HP を初期値にして、変わったら知らせてもらう。自機の Awake で決まった後なので、ここで読む
        if (_playerLife == null)
        {
            _playerLife = FindAnyObjectByType<PlayerLife>();
        }
        if (_playerLife != null)
        {
            _currentHp = _playerLife.CurrentHp;
            _maxHp = Mathf.Max(1, _playerLife.MaxHp);
            _playerLife.HpChanged -= OnHpChanged;
            _playerLife.HpChanged += OnHpChanged;
            _playerLife.Healed -= OnHealed;
            _playerLife.Healed += OnHealed;
        }
        RefreshHp();
        SetBossTimeVisible(_bossTimeScore.HasStarted);
    }

    private void Update()
    {
        if (_isBossTimeVisible)
        {
            RefreshTime();
        }

        // 回復したときの文字の色を、だんだん元に戻す
        if (_healFlashLeft > 0f)
        {
            _healFlashLeft -= Time.deltaTime;
            float t = _healFlashSeconds > 0f ? Mathf.Clamp01(_healFlashLeft / _healFlashSeconds) : 0f;
            _livesText.color = Color.Lerp(_livesTextColor, _healFlashColor, t);
        }
    }

    private void OnDisable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreChanged -= RefreshScore;
            _scoreManager.OnComboMultiplierChanged -= RefreshComboMultiplier;
        }

        GameEvents.OnPlayerDied -= OnPlayerDied;
        GameEvents.OnBossStarted -= OnBossStarted;

        if (_playerLife != null)
        {
            _playerLife.HpChanged -= OnHpChanged;
            _playerLife.Healed -= OnHealed;
        }
    }

    private void OnHpChanged(int hp, int maxHp)
    {
        _currentHp = hp;
        _maxHp = Mathf.Max(1, maxHp);
        RefreshHp();
    }

    private void OnHealed(int amount)
    {
        // 回復したことがわかるように、HP の文字を一瞬回復の色にする
        _healFlashLeft = _healFlashSeconds;
        _livesText.color = _healFlashColor;
    }

    private void OnPlayerDied()
    {
        _currentHp = 0;
        RefreshHp();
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
        _timeText.text = $"Time: {minutes:00}:{seconds:00}.{centiseconds:00}";
    }

    private void RefreshHp()
    {
        // HP を「HP 75」のように数字で出し、バーがあれば割合に合わせて減らす。
        _livesText.text = $"HP {_currentHp}";

        if (_hpFillImage != null)
        {
            _hpFillImage.fillAmount = Mathf.Clamp01((float)_currentHp / _maxHp);
        }
    }
}
