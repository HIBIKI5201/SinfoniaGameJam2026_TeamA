using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ボス戦中だけ、ボスのHPバー・怒りゲージ・怒りレベルを表示する。
/// HPと怒りゲージは生成されたボスから現在値を読み取り、
/// 怒りレベルはGameEventsから受け取る。
/// </summary>
public class BossStatusHudController : MonoBehaviour
{
    private const int MinAngerLevel = 1;
    private const int MaxAngerLevel = 5;
    private const float ShakeCycles = 3f;
    private const float DiagnosticLogIntervalSeconds = 0.5f;

    [SerializeField] private GameObject _root;
    [SerializeField] private BossBattleStarter _bossBattleStarter;
    [SerializeField] private Image _healthFillImage;
    [SerializeField] private Image _angerFillImage;
    [SerializeField] private Image[] _angerLevelImages;
    [SerializeField] private Color _activeAngerLevelColor = Color.red;
    [SerializeField] private Color _inactiveAngerLevelColor = new Color(0.25f, 0.25f, 0.25f, 1f);

    [Tooltip("怒りレベルに届いているときの絵。空なら絵は替えず、色だけ変える")]
    [SerializeField] private Sprite _activeAngerLevelSprite;

    [Tooltip("怒りレベルに届いていないときの絵。空なら絵は替えず、色だけ変える")]
    [SerializeField] private Sprite _inactiveAngerLevelSprite;
    [SerializeField] private float _levelUpShakeSeconds = 0.25f;
    [SerializeField] private float _levelUpShakeAmplitude = 8f;

    // ゲージが動かない原因を切り分けるための一時的な診断表示。確認後はチェックを外す。
    [SerializeField] private bool _showConnectionDiagnostics;

    [Tooltip("ボス戦が始まったとき、HP バーが 0 から満タンまで伸びる秒数（村田が追加）。0 なら伸ばさない")]
    [SerializeField] private float _introFillSeconds = 1.6f;

    // HP バーが伸びている途中の経過秒数（伸ばしていないときはマイナス）
    private float _introElapsed = -1f;

    // HP バーが伸びるときの「チチチ」の音を、次に鳴らす経過秒数
    private float _introNextTick;

    private BossHealth _bossHealth;
    private BossAnger _bossAnger;
    private RectTransform _rootRectTransform;
    private Vector2 _rootOriginalPosition;
    private int _currentAngerLevel = MinAngerLevel;
    private float _shakeElapsedSeconds;
    private bool _isShaking;
    private bool _isBossBattleActive;
    private bool _hasLoggedConnectionError;
    private float _diagnosticElapsedSeconds;
    private FillRectState _healthFillRectState;
    private FillRectState _angerFillRectState;

    // Spriteが未設定のImageはFillAmountで切り取れないため、元の幅を覚えてRectTransformの幅で表す。
    private struct FillRectState
    {
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
        public Vector2 OffsetMin;
        public Vector2 OffsetMax;
    }

    private void Awake()
    {
        if (_root == null || _healthFillImage == null || _angerFillImage == null ||
            _angerLevelImages == null || _angerLevelImages.Length != MaxAngerLevel)
        {
            Debug.LogError(
                "BossStatusHudControllerの参照がInspectorで設定されていません。怒りレベルの丸は5つ割り当ててください。",
                this);
            enabled = false;
            return;
        }

        for (int i = 0; i < _angerLevelImages.Length; i++)
        {
            if (_angerLevelImages[i] == null)
            {
                Debug.LogError("BossStatusHudControllerの怒りレベルの丸がInspectorで設定されていません。", this);
                enabled = false;
                return;
            }
        }

        if (_root == gameObject || transform.IsChildOf(_root.transform))
        {
            // Rootを隠したときに自分も止まると、次のボス戦開始を受け取れなくなる。
            Debug.LogError("BossStatusHudControllerはRootの外のGameObjectに付けてください。", this);
            enabled = false;
            return;
        }

        _rootRectTransform = _root.GetComponent<RectTransform>();
        if (_rootRectTransform == null)
        {
            Debug.LogError("BossStatusHudControllerのRootにはRectTransformが必要です。", this);
            enabled = false;
            return;
        }

        _rootOriginalPosition = _rootRectTransform.anchoredPosition;
        ConfigureFillImage(_healthFillImage, new Color(0.4f, 0.9f, 1f, 1f));
        ConfigureFillImage(_angerFillImage, new Color(1f, 0.45f, 0.05f, 1f));
        _healthFillRectState = CaptureFillRectState(_healthFillImage);
        _angerFillRectState = CaptureFillRectState(_angerFillImage);
        ResetDisplay();
        _root.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvents.OnBossStarted += OnBossStarted;
        GameEvents.OnBossAngerChanged += OnBossAngerChanged;
        GameEvents.OnBossDefeated += OnBossDefeated;
        GameEvents.OnPlayerDied += OnPlayerDied;

        // UIがボス戦の途中で有効化された場合も、生成済みのボスへ接続する。
        if (_bossBattleStarter != null && _bossBattleStarter.IsStarted)
        {
            _isBossBattleActive = true;
            ConnectToSpawnedBoss();
            _root.SetActive(true);
        }
    }

    private void Update()
    {
        UpdateIntroFill();

        if (_isBossBattleActive)
        {
            // ボスの生成が開始イベントより後だった場合も、生成された時点で接続する。
            if (_bossHealth == null && _bossAnger == null)
            {
                ConnectToSpawnedBoss();
            }

            // GaugeChangedの発火タイミングに左右されないよう、現在値も毎フレーム反映する。
            RefreshFromBoss(false);
            LogConnectionDiagnosticsIfNeeded();
        }

        if (!_isShaking)
        {
            return;
        }

        _shakeElapsedSeconds += Time.deltaTime;
        float progress = _levelUpShakeSeconds > 0f
            ? _shakeElapsedSeconds / _levelUpShakeSeconds
            : 1f;

        if (progress >= 1f)
        {
            StopShake();
            return;
        }

        // 最初に大きく、終わりに向けて小さくなる横揺れにする。
        float offsetX = Mathf.Sin(progress * ShakeCycles * Mathf.PI * 2f) *
                        _levelUpShakeAmplitude * (1f - progress);
        _rootRectTransform.anchoredPosition =
            _rootOriginalPosition + new Vector2(offsetX, 0f);
    }

    private void OnDisable()
    {
        GameEvents.OnBossStarted -= OnBossStarted;
        GameEvents.OnBossAngerChanged -= OnBossAngerChanged;
        GameEvents.OnBossDefeated -= OnBossDefeated;
        GameEvents.OnPlayerDied -= OnPlayerDied;

        _isBossBattleActive = false;
        DisconnectFromBoss();
        StopShake();
    }

    /// <summary>
    /// ボスの現在HPと最大HPから、HPバーの長さを更新する。
    /// </summary>
    public void SetBossHealth(float currentHealth, float maxHealth)
    {
        float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        // 始まりの演出中は、伸びている長さまでしか出さない
        if (_introElapsed >= 0f) ratio = Mathf.Min(ratio, _introElapsed / _introFillSeconds);
        SetFillRatio(_healthFillImage, ratio, _healthFillRectState);
    }

    /// <summary>
    /// 怒りゲージの割合を0から1で受け取り、ゲージの長さを更新する。
    /// </summary>
    public void SetAngerGaugeRatio(float ratio)
    {
        SetFillRatio(_angerFillImage, ratio, _angerFillRectState);
    }

    /// <summary>
    /// 怒りレベルを1から5で受け取り、赤くする丸の数を更新する。
    /// レベルが上がったときは、気づけるようにUIを少し揺らす。
    /// </summary>
    public void SetAngerLevel(int level)
    {
        RefreshAngerLevel(level, true);
    }

    private void OnBossStarted()
    {
        _isBossBattleActive = true;
        _introElapsed = _introFillSeconds > 0f ? 0f : -1f;
        _introNextTick = 0f;
        _hasLoggedConnectionError = false;
        ResetDisplay();
        ConnectToSpawnedBoss();
        _root.SetActive(true);
    }

    private void ConnectToSpawnedBoss()
    {
        DisconnectFromBoss();

        if (_bossBattleStarter == null)
        {
            LogConnectionError(
                "BossStatusHudControllerのBoss Battle StarterがInspectorで割り当てられていません。" +
                "怒りレベルは表示できますが、HPバーと怒りゲージは動きません。");
            return;
        }

        // 開始イベントの時点でまだ生成されていない場合は、Updateで再試行する。
        if (_bossBattleStarter.Boss == null)
        {
            return;
        }

        // BossHealthやBossAngerがボスPrefabの子オブジェクトに付いていても接続できるようにする。
        _bossHealth = _bossBattleStarter.Boss.GetComponentInChildren<BossHealth>(true);
        if (_bossHealth == null)
        {
            _bossHealth = _bossBattleStarter.Boss.GetComponentInParent<BossHealth>();
        }

        _bossAnger = _bossBattleStarter.Boss.GetComponentInChildren<BossAnger>(true);
        if (_bossAnger == null)
        {
            _bossAnger = _bossBattleStarter.Boss.GetComponentInParent<BossAnger>();
        }

        if (_bossHealth != null)
        {
            _bossHealth.HpChanged += OnBossHealthChanged;
        }

        if (_bossAnger != null)
        {
            _bossAnger.GaugeChanged += OnBossAngerGaugeChanged;
        }

        if (_bossHealth == null || _bossAnger == null)
        {
            LogConnectionError(
                "生成されたボスからBossHealthまたはBossAngerが見つかりません。" +
                "Boss Battle Starterが、実際にボスを生成するオブジェクトか確認してください。");
        }

        RefreshFromBoss(true);
    }

    private void LogConnectionError(string message)
    {
        // Updateで接続を再試行しても、Consoleへ同じエラーを出し続けないようにする。
        if (_hasLoggedConnectionError)
        {
            return;
        }

        _hasLoggedConnectionError = true;
        Debug.LogError(message, this);
    }

    private void LogConnectionDiagnosticsIfNeeded()
    {
        if (!_showConnectionDiagnostics)
        {
            return;
        }

        _diagnosticElapsedSeconds += Time.unscaledDeltaTime;
        if (_diagnosticElapsedSeconds < DiagnosticLogIntervalSeconds)
        {
            return;
        }

        _diagnosticElapsedSeconds = 0f;

        string starterName = _bossBattleStarter != null ? _bossBattleStarter.name : "未割り当て";
        bool isStarted = _bossBattleStarter != null && _bossBattleStarter.IsStarted;
        string bossName = _bossBattleStarter != null && _bossBattleStarter.Boss != null
            ? _bossBattleStarter.Boss.name
            : "なし";
        string bossHealth = _bossHealth != null ? $"{_bossHealth.Hp}/{_bossHealth.MaxHp}" : "なし";
        string bossAnger = _bossAnger != null
            ? $"Gauge={_bossAnger.Gauge:F2}, Level={_bossAnger.Level}"
            : "なし";
        Rect angerFillRect = _angerFillImage.rectTransform.rect;
        string parentName = _angerFillImage.transform.parent != null
            ? _angerFillImage.transform.parent.name
            : "なし";
        string spriteName = _angerFillImage.sprite != null ? _angerFillImage.sprite.name : "なし";
        string materialName = _angerFillImage.material != null ? _angerFillImage.material.name : "なし";
        Color angerFillColor = _angerFillImage.color;
        Vector2 angerFillPosition = _angerFillImage.rectTransform.anchoredPosition;
        Vector3 angerFillWorldPosition = _angerFillImage.transform.position;
        Vector3 angerFillScale = _angerFillImage.transform.lossyScale;

        Debug.Log(
            $"[BossStatusHud診断] Starter={starterName}, IsStarted={isStarted}, Boss={bossName}, " +
            $"BossHealth={bossHealth}, BossAnger={bossAnger}, " +
            $"AngerFill={_angerFillImage.name}, FillAmount={_angerFillImage.fillAmount:F2}, " +
            $"Rect={angerFillRect.width:F0}x{angerFillRect.height:F0}, " +
            $"Position={angerFillPosition.x:F0},{angerFillPosition.y:F0}, " +
            $"WorldPosition={angerFillWorldPosition.x:F0},{angerFillWorldPosition.y:F0}, " +
            $"Scale={angerFillScale.x:F2},{angerFillScale.y:F2}, Parent={parentName}, " +
            $"SiblingIndex={_angerFillImage.transform.GetSiblingIndex()}, Sprite={spriteName}, Material={materialName}, " +
            $"Color=({angerFillColor.r:F2},{angerFillColor.g:F2},{angerFillColor.b:F2},{angerFillColor.a:F2}), " +
            $"CanvasAlpha={_angerFillImage.canvasRenderer.GetAlpha():F2}, " +
            $"Active={_angerFillImage.gameObject.activeInHierarchy}, Enabled={_angerFillImage.enabled}",
            this);
    }

    private void DisconnectFromBoss()
    {
        if (_bossHealth != null)
        {
            _bossHealth.HpChanged -= OnBossHealthChanged;
        }

        if (_bossAnger != null)
        {
            _bossAnger.GaugeChanged -= OnBossAngerGaugeChanged;
        }

        _bossHealth = null;
        _bossAnger = null;
    }

    /// <summary>
    /// ボス戦の始まりに、HP バーを 0 から満タンまで伸ばす（村田が追加）。
    /// </summary>
    private void UpdateIntroFill()
    {
        if (_introElapsed < 0f) return;

        _introElapsed += Time.deltaTime;
        if (_introElapsed >= _introNextTick)
        {
            _introNextTick += 0.07f;
            LumenSound.PlaySeQuiet(SeType.UiMove, 0.3f);
        }

        if (_introElapsed >= _introFillSeconds)
        {
            _introElapsed = -1f;
            LumenSound.PlaySeQuiet(SeType.UiDecide, 0.7f);
        }

        if (_bossHealth != null) SetBossHealth(_bossHealth.Hp, _bossHealth.MaxHp);
        else SetFillRatio(_healthFillImage, _introElapsed >= 0f ? _introElapsed / _introFillSeconds : 1f, _healthFillRectState);
    }

    private void OnBossHealthChanged(int currentHealth, int maxHealth)
    {
        SetBossHealth(currentHealth, maxHealth);
    }

    private void OnBossAngerGaugeChanged(float gauge)
    {
        SetAngerGaugeRatio(gauge);
    }

    private void RefreshFromBoss(bool canRefreshAngerLevel)
    {
        // イベントを受け取る前から決まっている現在値も表示へ合わせる。
        if (_bossHealth != null)
        {
            SetBossHealth(_bossHealth.Hp, _bossHealth.MaxHp);
        }

        if (_bossAnger != null)
        {
            SetAngerGaugeRatio(_bossAnger.Gauge);

            // 毎フレームの更新でレベルまで先に変えると、上昇時の揺れを検出できなくなる。
            if (canRefreshAngerLevel)
            {
                RefreshAngerLevel(_bossAnger.Level, false);
            }
        }
    }

    private void RefreshAngerLevel(int level, bool canShake)
    {
        int clampedLevel = Mathf.Clamp(level, MinAngerLevel, MaxAngerLevel);
        bool hasLevelIncreased = clampedLevel > _currentAngerLevel;
        _currentAngerLevel = clampedLevel;
        RefreshAngerLevelImages();

        if (canShake && hasLevelIncreased && _root.activeSelf)
        {
            StartShake();
        }
    }

    private void OnBossAngerChanged(int level)
    {
        SetAngerLevel(level);
    }

    private void OnBossDefeated()
    {
        Hide();
    }

    private void OnPlayerDied()
    {
        Hide();
    }

    private void Hide()
    {
        _isBossBattleActive = false;
        StopShake();
        _root.SetActive(false);
    }

    private void ResetDisplay()
    {
        StopShake();
        SetBossHealth(1f, 1f);
        SetAngerGaugeRatio(0f);
        _currentAngerLevel = MinAngerLevel;
        RefreshAngerLevelImages();
    }

    private void RefreshAngerLevelImages()
    {
        for (int i = 0; i < _angerLevelImages.Length; i++)
        {
            bool isActive = i < _currentAngerLevel;
            _angerLevelImages[i].color = isActive
                ? _activeAngerLevelColor
                : _inactiveAngerLevelColor;

            // 光っている絵と空の絵が両方あれば、レベルに合わせて絵も切り替える
            if (_activeAngerLevelSprite != null && _inactiveAngerLevelSprite != null)
            {
                _angerLevelImages[i].sprite = isActive
                    ? _activeAngerLevelSprite
                    : _inactiveAngerLevelSprite;
            }
        }
    }

    private FillRectState CaptureFillRectState(Image image)
    {
        RectTransform rectTransform = image.rectTransform;
        return new FillRectState
        {
            AnchorMin = rectTransform.anchorMin,
            AnchorMax = rectTransform.anchorMax,
            OffsetMin = rectTransform.offsetMin,
            OffsetMax = rectTransform.offsetMax
        };
    }

    private void SetFillRatio(Image image, float ratio, FillRectState originalRectState)
    {
        float clampedRatio = Mathf.Clamp01(ratio);
        image.fillAmount = clampedRatio;

        RectTransform rectTransform = image.rectTransform;

        // Spriteがある場合はFillAmountで切り取れるため、RectTransformは元の幅へ戻す。
        if (image.sprite != null)
        {
            rectTransform.anchorMax = originalRectState.AnchorMax;
            rectTransform.offsetMax = originalRectState.OffsetMax;
            return;
        }

        // SpriteがないImageはFillAmountが効かず全体が描画されるため、左端を固定して幅だけを変える。
        Vector2 anchorMax = rectTransform.anchorMax;
        anchorMax.x = originalRectState.AnchorMin.x +
                      (originalRectState.AnchorMax.x - originalRectState.AnchorMin.x) * clampedRatio;
        rectTransform.anchorMax = anchorMax;

        Vector2 offsetMax = rectTransform.offsetMax;
        offsetMax.x = originalRectState.OffsetMin.x +
                      (originalRectState.OffsetMax.x - originalRectState.OffsetMin.x) * clampedRatio;
        rectTransform.offsetMax = offsetMax;
    }

    private void ConfigureFillImage(Image image, Color fallbackColor)
    {
        // Fill用Image自体が非表示だと値が変わっても見えないため、表示状態へ戻す。
        image.gameObject.SetActive(true);
        image.enabled = true;
        image.canvasRenderer.SetAlpha(1f);
        image.material = null;

        // 背景側のMask・CanvasGroup・表示順に隠されないよう、位置と大きさを保ったままRoot直下へ移す。
        // RootにLayoutGroupがある場合は、レイアウトを壊さないため元の親のままにする。
        if (_root.GetComponent<LayoutGroup>() == null &&
            image.gameObject != _root &&
            image.transform.parent != _root.transform)
        {
            image.transform.SetParent(_root.transform, true);
        }

        image.transform.SetAsLastSibling();

        // Inspectorで設定し忘れても、左から右へ伸びるバーとして動くようにする。
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillCenter = true;
        image.preserveAspect = false;

        // 背景と同化するほど暗い色や透明な色だと変化が見えないため、見える色へ戻す。
        Color color = image.color;
        if (color.a <= 0f || Mathf.Max(color.r, Mathf.Max(color.g, color.b)) < 0.2f)
        {
            image.color = fallbackColor;
        }
        else if (color.a < 1f)
        {
            color.a = 1f;
            image.color = color;
        }
    }

    private void StartShake()
    {
        _shakeElapsedSeconds = 0f;
        _isShaking = true;
    }

    private void StopShake()
    {
        _isShaking = false;
        _shakeElapsedSeconds = 0f;

        if (_rootRectTransform != null)
        {
            _rootRectTransform.anchoredPosition = _rootOriginalPosition;
        }
    }
}
