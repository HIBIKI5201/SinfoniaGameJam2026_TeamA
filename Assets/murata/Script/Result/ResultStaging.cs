using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// リザルト画面の演出とボタン
// 見出しドーン → 内訳が 1 行ずつカウントアップ → スコアがドドドッと増える → ランクのハンコ → NEW RECORD
// とちゅうで何か押すと、最後まで一気に飛ばす。UI はシーンに置いた物を使う（Hierarchy で直せる）
public class ResultStaging : MonoBehaviour
{
    // 内訳の 1 行（ラベルと値）
    [System.Serializable]
    private class Row
    {
        [Tooltip("行のまとまり（出てくるときに動かす）")]
        public RectTransform Root;

        [Tooltip("値の文字")]
        public TMP_Text Value;
    }

    // ランクの決め方（上から順に、Score 以上ならそのランク）
    [System.Serializable]
    private class RankRule
    {
        public string Letter = "S";
        public int Score;
        public Color Color = Color.white;
    }

    [Header("つなぐもの")]
    [Tooltip("ゆらすためのまとまり（Flash 以外の UI 全部の親）")]
    [SerializeField] private RectTransform _content;

    [Tooltip("画面を光らせる白い板")]
    [SerializeField] private Image _flash;

    [Tooltip("STAGE CLEAR / GAME OVER")]
    [SerializeField] private TMP_Text _header;

    [Tooltip("見出しの下の小さい文字")]
    [SerializeField] private TMP_Text _subHeader;

    [Tooltip("内訳の枠")]
    [SerializeField] private RectTransform _panel;

    [Tooltip("内訳の行（たおした数・ステルス・コンボ・距離ボーナス・ボスタイム・タイムボーナス の順）")]
    [SerializeField] private Row[] _rows;

    [Tooltip("SCORE の文字")]
    [SerializeField] private TMP_Text _scoreLabel;

    [Tooltip("スコアの数字")]
    [SerializeField] private TMP_Text _scoreValue;

    [Tooltip("ハイスコアの文字")]
    [SerializeField] private TMP_Text _bestText;

    [Tooltip("ランキングの順位の文字")]
    [SerializeField] private TMP_Text _rankingText;

    [Tooltip("RANK の文字")]
    [SerializeField] private TMP_Text _rankLabel;

    [Tooltip("ランクの大きな文字（S・A・B…）")]
    [SerializeField] private TMP_Text _rankLetter;

    [Tooltip("NEW RECORD の文字")]
    [SerializeField] private TMP_Text _newRecord;

    [Tooltip("自己ベスト更新の文字（名前ごとの自己ベストを超えたときに出る）")]
    [SerializeField] private TMP_Text _personalBest;

    [Tooltip("ボタンのまとまり")]
    [SerializeField] private CanvasGroup _buttonsGroup;

    [Tooltip("もういちど")]
    [SerializeField] private Button _retryButton;

    [Tooltip("タイトルへ")]
    [SerializeField] private Button _titleButton;

    [Tooltip("「とばす」の案内")]
    [SerializeField] private TMP_Text _skipHint;

    [Tooltip("背景のまとまり（潜水艇・ライト）。なくても動く")]
    [SerializeField] private Transform _scenery;

    [Header("見本")]
    [Tooltip("このシーンだけで再生したときに、ゲームオーバーの見本を出す（ふつうに遊んだときは関係ない）")]
    [SerializeField] private bool _previewGameOver;

    [Header("シーン")]
    [Tooltip("もういちど遊ぶステージ（結果にステージ名がないときに使う）")]
    [SerializeField] private string _fallbackStageScene = "TestStage1Scene";

    [Tooltip("タイトルのシーン名")]
    [SerializeField] private string _titleScene = "TestTitleScene";

    [Header("色")]
    [Tooltip("クリアの見出しの色")]
    [SerializeField] private Color _clearColor = new Color(1f, 0.9f, 0.4f, 1f);

    [Tooltip("ゲームオーバーの見出しの色")]
    [SerializeField] private Color _gameOverColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Tooltip("値の色")]
    [SerializeField] private Color _valueColor = new Color(0.7f, 1f, 1f, 1f);

    [Tooltip("ランクの決め方。上から順に見て、スコアが Score 以上なら、そのランク")]
    [SerializeField] private RankRule[] _ranks =
    {
        new RankRule { Letter = "S", Score = 40000, Color = new Color(1f, 0.85f, 0.3f, 1f) },
        new RankRule { Letter = "A", Score = 25000, Color = new Color(1f, 0.5f, 0.3f, 1f) },
        new RankRule { Letter = "B", Score = 12000, Color = new Color(0.45f, 1f, 1f, 1f) },
        new RankRule { Letter = "C", Score = 5000, Color = new Color(0.6f, 1f, 0.6f, 1f) },
        new RankRule { Letter = "D", Score = 0, Color = new Color(0.7f, 0.75f, 0.8f, 1f) },
    };

    [Header("テンポ")]
    [Tooltip("スコアが増えていく秒数")]
    [SerializeField, Min(0.1f)] private float _scoreCountSeconds = 1.6f;

    [Tooltip("内訳 1 行が増えていく秒数")]
    [SerializeField, Min(0.05f)] private float _rowCountSeconds = 0.35f;

    [Tooltip("ゆれの強さ（ピクセル）")]
    [SerializeField] private float _shakeStrength = 28f;

    // 今回の結果
    private bool _isClear;
    private int _score;
    private int[] _rowTargets;
    private string[] _rowFinalTexts;
    private RankRule _rank;
    private bool _isNewRecord;
    private bool _isPersonalBest;
    private int _previousBest;

    private Vector2 _contentHome;
    private Vector2 _panelHome;
    private float _shakeTime;
    private float _shakePower;
    private bool _finished;
    private bool _loading;
    private Coroutine _sequence;
    private string _rankingResult;

    // 背景の潜水艇
    private Transform _submarine;
    private Vector3 _submarineHome;
    private Light2D _beam;
    private Light2D _globalLight;
    private float _sinkStart;
    private float _beamIntensity;

    private static Sprite _starSprite;

    /// <summary>
    /// 結果を読んで、全部かくしてから演出を始める。
    /// </summary>
    private void Start()
    {
        Time.timeScale = 1f;
        ReadResult();
        FindScenery();

        _contentHome = _content != null ? _content.anchoredPosition : Vector2.zero;
        _panelHome = _panel != null ? _panel.anchoredPosition : Vector2.zero;

        if (_retryButton != null) _retryButton.onClick.AddListener(OnRetry);
        if (_titleButton != null) _titleButton.onClick.AddListener(OnTitle);

        _sinkStart = Time.unscaledTime;
        HideAll();
        // リザルトは BGM なし（クリア・ゲームオーバーの効果音だけ）
        LumenSound.StopBgm();
        StartCoroutine(FetchRanking());
        _sequence = StartCoroutine(Sequence());
    }

    /// <summary>
    /// ゆれ・背景の動き・とばす操作を見る。
    /// </summary>
    private void Update()
    {
        UpdateShake();
        UpdateScenery();
        UpdateNewRecordGlow();

        if (!_finished && SkipPressed())
        {
            if (_sequence != null) StopCoroutine(_sequence);
            ShowFinal();
        }
    }

    /// <summary>
    /// GameResultData から結果を読む。結果がないとき（このシーンだけ再生したとき）は見本を出す。
    /// </summary>
    private void ReadResult()
    {
        bool has = GameResultData.HasResult;
        _isClear = has ? GameResultData.IsClear : !_previewGameOver;
        _score = has ? GameResultData.Score : (_previewGameOver ? 8120 : 23450);
        _isNewRecord = has ? GameResultData.IsNewRecord : !_previewGameOver;
        _isPersonalBest = has ? RankingStore.LastIsPersonalBest : true;
        _previousBest = has ? RankingStore.LastPreviousBest : (_previewGameOver ? 5600 : 18200);

        int defeated = has ? GameResultData.DefeatedCount : 48;
        int stealth = has ? GameResultData.StealthKillCount : 12;
        float combo = has ? GameResultData.HighestComboMultiplier : 2.5f;
        bool hasBossTime = has ? GameResultData.HasBossTime : !_previewGameOver;
        float bossSeconds = has ? GameResultData.BossElapsedSeconds : 63.42f;
        int bossBonus = has ? GameResultData.BossTimeBonus : (_previewGameOver ? 0 : 1530);
        int closeBonus = has ? CloseBonusTracker.Total : 2340;

        // カウントアップする数（コンボは 10 倍、ボスタイムは 100 分の 1 秒で数える）
        _rowTargets = new[] { defeated, stealth, Mathf.RoundToInt(combo * 10f), closeBonus, hasBossTime ? Mathf.RoundToInt(bossSeconds * 100f) : 0, bossBonus };
        _rowFinalTexts = new[]
        {
            defeated.ToString(),
            stealth.ToString(),
            $"×{combo:0.0}",
            $"+{closeBonus}",
            hasBossTime ? FormatTime(bossSeconds) : "--:--.--",
            $"+{bossBonus}",
        };

        _rank = _ranks.Length > 0 ? _ranks[_ranks.Length - 1] : new RankRule { Letter = "-" };
        foreach (RankRule rule in _ranks)
        {
            if (_score >= rule.Score)
            {
                _rank = rule;
                break;
            }
        }

        int best = has ? GameResultData.HighScore : _score;
        if (_bestText != null) _bestText.text = $"BEST  {best}";
    }

    /// <summary>
    /// 演出の順番。
    /// </summary>
    private IEnumerator Sequence()
    {
        yield return Wait(0.35f);

        // 見出しドーン
        _header.text = _isClear ? "STAGE CLEAR" : "GAME OVER";
        _header.color = _isClear ? _clearColor : _gameOverColor;
        LumenSound.PlaySeQuiet(_isClear ? SeType.Clear : SeType.GameOver, 0.8f);
        yield return Slam(_header.rectTransform, 3f, 0.25f, _header);
        Shake(1f);
        Flash(_isClear ? 0.7f : 0.45f, _isClear ? Color.white : new Color(1f, 0.3f, 0.3f));
        yield return FadeText(_subHeader, 0.3f);

        // 内訳の枠をすべりこませる
        yield return SlideIn(_panel, _panelHome + new Vector2(-1400f, 0f), _panelHome, 0.35f);

        // 内訳を 1 行ずつ
        for (int i = 0; i < _rows.Length; i++)
        {
            yield return ShowRow(i);
        }

        // スコアをドドドッと
        yield return FadeText(_scoreLabel, 0.15f);
        yield return CountScore();
        LumenSound.PlaySeQuiet(SeType.StealthKill, 0.8f);
        Shake(0.8f);
        Flash(0.35f, Color.white);
        yield return Pop(_scoreValue.rectTransform, 1.5f, 0.2f);

        yield return FadeText(_bestText, 0.2f);
        yield return Wait(0.25f);

        // ランクのハンコ
        yield return FadeText(_rankLabel, 0.15f);
        yield return StampRank();
        yield return Wait(0.3f);

        // NEW RECORD
        if (_isNewRecord) yield return ShowNewRecord();
        if (_isPersonalBest) yield return ShowPersonalBest();

        yield return ShowButtons();
    }

    /// <summary>
    /// 内訳の 1 行を出して、値をカウントアップする。
    /// </summary>
    private IEnumerator ShowRow(int index)
    {
        Row row = _rows[index];
        if (row == null || row.Root == null) yield break;

        Vector2 home = row.Root.anchoredPosition;
        SetGroupAlpha(row.Root, 1f);
        StartCoroutine(SlideIn(row.Root, home + new Vector2(120f, 0f), home, 0.18f));

        int target = _rowTargets[index];
        float elapsed = 0f;
        while (elapsed < _rowCountSeconds && target > 0)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EaseOut(elapsed / _rowCountSeconds);
            row.Value.text = RowText(index, Mathf.RoundToInt(target * t));
            LumenSound.PlaySeQuiet(SeType.UiMove, 0.3f, 0.09f);
            yield return null;
        }
        row.Value.text = _rowFinalTexts[index];
        LumenSound.PlaySeQuiet(SeType.EnemyKilled, 0.6f);
        yield return Pop(row.Value.rectTransform, 1.35f, 0.12f);
    }

    /// <summary>
    /// スコアの数字を増やしていく。終わりに近いほどゆっくり。
    /// </summary>
    private IEnumerator CountScore()
    {
        SetAlpha(_scoreValue, 1f);
        float elapsed = 0f;
        while (elapsed < _scoreCountSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EaseOut(elapsed / _scoreCountSeconds);
            _scoreValue.text = Mathf.RoundToInt(_score * t).ToString();

            // 増えている間は小さくぶるぶるさせる
            _scoreValue.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(elapsed * 60f) * 0.03f);
            LumenSound.PlaySeQuiet(SeType.UiMove, 0.35f, 0.08f);
            yield return null;
        }
        _scoreValue.text = _score.ToString();
        _scoreValue.rectTransform.localScale = Vector3.one;
    }

    /// <summary>
    /// ランクの文字を、ランクの色でふわっと出す（動きはつけない）。
    /// </summary>
    private IEnumerator StampRank()
    {
        _rankLetter.text = _rank.Letter;
        _rankLetter.color = _rank.Color;
        RectTransform rect = _rankLetter.rectTransform;
        rect.localScale = Vector3.one;
        rect.localEulerAngles = Vector3.zero;
        LumenSound.PlaySeQuiet(SeType.UiDecide, 0.6f);
        yield return FadeText(_rankLetter, 0.3f);
    }

    /// <summary>
    /// NEW RECORD を出して、キラキラを飛ばす。
    /// </summary>
    private IEnumerator ShowNewRecord()
    {
        _newRecord.gameObject.SetActive(true);
        LumenSound.PlaySeQuiet(SeType.Clear, 0.7f);
        Burst(_newRecord.rectTransform, new Color(1f, 0.95f, 0.5f), 20, 380f);
        yield return Slam(_newRecord.rectTransform, 2.5f, 0.2f, _newRecord);
    }

    /// <summary>
    /// 自己ベスト更新を出す。前の自己ベストからいくつ上がったかも出す。
    /// </summary>
    private IEnumerator ShowPersonalBest()
    {
        if (_personalBest == null) yield break;
        _personalBest.text = PersonalBestText();
        _personalBest.gameObject.SetActive(true);
        LumenSound.PlaySeQuiet(SeType.StealthKill, 0.8f);
        Burst(_personalBest.rectTransform, new Color(0.5f, 1f, 1f), 14, 300f);
        yield return Slam(_personalBest.rectTransform, 2.2f, 0.18f, _personalBest);
        yield return Wait(0.2f);
    }

    /// <summary>
    /// 自己ベストの文。はじめての記録なら、そう書く。
    /// </summary>
    private string PersonalBestText()
    {
        return _previousBest > 0
            ? $"じこベスト更新！\n<size=60%>{_previousBest} → {_score}</size>"
            : "はじめての記録！";
    }

    /// <summary>
    /// ボタンを出して、選べるようにする。
    /// </summary>
    private IEnumerator ShowButtons()
    {
        _finished = true;
        ShowRankingText();
        if (_skipHint != null) _skipHint.gameObject.SetActive(false);

        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            _buttonsGroup.alpha = elapsed / 0.3f;
            yield return null;
        }
        EnableButtons();
    }

    /// <summary>
    /// とばしたときに、全部を最後の状態にする。
    /// </summary>
    private void ShowFinal()
    {
        _finished = true;
        StopAllCoroutines();
        StartCoroutine(FetchRanking());

        _header.text = _isClear ? "STAGE CLEAR" : "GAME OVER";
        _header.color = _isClear ? _clearColor : _gameOverColor;
        ResetRect(_header.rectTransform);
        SetAlpha(_subHeader, 1f);
        if (_panel != null) _panel.anchoredPosition = _panelHome;
        SetGroupAlpha(_panel, 1f);

        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i] == null || _rows[i].Root == null) continue;
            SetGroupAlpha(_rows[i].Root, 1f);
            _rows[i].Value.text = _rowFinalTexts[i];
            ResetRect(_rows[i].Value.rectTransform);
        }

        SetAlpha(_scoreLabel, 1f);
        SetAlpha(_scoreValue, 1f);
        _scoreValue.text = _score.ToString();
        ResetRect(_scoreValue.rectTransform);
        SetAlpha(_bestText, 1f);
        SetAlpha(_rankLabel, 1f);

        _rankLetter.text = _rank.Letter;
        _rankLetter.color = _rank.Color;
        _rankLetter.rectTransform.localScale = Vector3.one;
        _rankLetter.rectTransform.localEulerAngles = Vector3.zero;

        if (_isNewRecord)
        {
            _newRecord.gameObject.SetActive(true);
            SetAlpha(_newRecord, 1f);
            ResetRect(_newRecord.rectTransform);
        }

        if (_isPersonalBest && _personalBest != null)
        {
            _personalBest.text = PersonalBestText();
            _personalBest.gameObject.SetActive(true);
            SetAlpha(_personalBest, 1f);
            ResetRect(_personalBest.rectTransform);
        }

        SetAlpha(_rankLetter, 1f);

        ShowRankingText();
        if (_skipHint != null) _skipHint.gameObject.SetActive(false);
        _buttonsGroup.alpha = 1f;
        EnableButtons();
    }

    /// <summary>
    /// 演出の前に、全部かくす。
    /// </summary>
    private void HideAll()
    {
        _header.text = "";
        SetAlpha(_subHeader, 0f);
        _subHeader.text = _isClear ? "MISSION COMPLETE" : "SIGNAL LOST...";
        _subHeader.color = _isClear ? new Color(0.7f, 1f, 1f) : new Color(1f, 0.6f, 0.6f);
        SetGroupAlpha(_panel, 1f);
        if (_panel != null) _panel.anchoredPosition = _panelHome + new Vector2(-1400f, 0f);

        foreach (Row row in _rows)
        {
            if (row == null || row.Root == null) continue;
            SetGroupAlpha(row.Root, 0f);
            row.Value.color = _valueColor;
        }

        SetAlpha(_scoreLabel, 0f);
        SetAlpha(_scoreValue, 0f);
        SetAlpha(_bestText, 0f);
        SetAlpha(_rankLabel, 0f);
        SetAlpha(_rankLetter, 0f);
        if (_rankingText != null) _rankingText.text = "";
        _newRecord.gameObject.SetActive(false);
        if (_personalBest != null) _personalBest.gameObject.SetActive(false);

        _buttonsGroup.alpha = 0f;
        _buttonsGroup.interactable = false;
        _buttonsGroup.blocksRaycasts = false;
        if (_flash != null) _flash.color = new Color(1f, 1f, 1f, 0f);
    }

    /// <summary>
    /// ボタンを押せるようにして、最初のボタンを選ぶ。
    /// </summary>
    private void EnableButtons()
    {
        _buttonsGroup.interactable = true;
        _buttonsGroup.blocksRaycasts = true;
        if (_retryButton != null && _retryButton.gameObject.activeInHierarchy) _retryButton.Select();
        else if (_titleButton != null) _titleButton.Select();
    }

    /// <summary>
    /// ランキングを読んで、何位かを調べる（オンラインの書きこみが終わるまで少し待つ）。
    /// </summary>
    private IEnumerator FetchRanking()
    {
        if (!GameResultData.HasResult) yield break;
        yield return new WaitForSecondsRealtime(RankingStore.UseOnline ? 1.2f : 0f);

        string me = RankingStore.PlayerName;
        RankingStore.Fetch((entries, online) =>
        {
            int place = -1;
            for (int i = 0; i < entries.Count && place < 0; i++)
            {
                if (entries[i].Name == me && entries[i].Score == _score) place = i + 1;
            }
            for (int i = 0; i < entries.Count && place < 0; i++)
            {
                if (entries[i].Name == me) place = i + 1;
            }

            string where = online ? "オンライン" : "ランキング";
            _rankingResult = place > 0 ? $"{me}　{where} <size=130%>{place}</size> 位！" : $"{me}　{where} ランク外";
            if (this != null) ShowRankingText();
        });
    }

    /// <summary>
    /// 順位がわかっていて、ボタンが出るところまで来ていたら表示する。
    /// </summary>
    private void ShowRankingText()
    {
        if (_rankingText == null || string.IsNullOrEmpty(_rankingResult)) return;
        if (!_finished) return;
        if (_rankingText.text == _rankingResult) return;
        _rankingText.text = _rankingResult;
        StartCoroutine(Pop(_rankingText.rectTransform, 1.3f, 0.15f));
    }

    /// <summary>
    /// もういちど遊ぶ。
    /// </summary>
    private void OnRetry()
    {
        string stage = GameResultData.HasResult && !string.IsNullOrEmpty(GameResultData.StageSceneName)
            ? GameResultData.StageSceneName
            : _fallbackStageScene;
        Load(stage);
    }

    /// <summary>
    /// タイトルへ戻る。
    /// </summary>
    private void OnTitle()
    {
        Load(_titleScene);
    }

    /// <summary>
    /// 連打しても 1 回だけシーンを読みこむ。
    /// </summary>
    private void Load(string scene)
    {
        if (_loading || string.IsNullOrEmpty(scene)) return;
        _loading = true;
        _buttonsGroup.interactable = false;
        LumenSound.PlaySe(SeType.UiDecide, UiSound.MinInterval);
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    /// <summary>
    /// 何か押されたか（とばす用）。
    /// </summary>
    private static bool SkipPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) return true;
        return false;
    }

    // ─── 背景 ───

    /// <summary>
    /// 背景の潜水艇とライトを探す。
    /// </summary>
    private void FindScenery()
    {
        if (_scenery == null) return;
        _submarine = _scenery.Find("Submarine");
        if (_submarine != null)
        {
            _submarineHome = _submarine.position;
            Transform beam = _submarine.Find("Beam");
            if (beam != null) _beam = beam.GetComponent<Light2D>();
            if (_beam != null) _beamIntensity = _beam.intensity;
        }
        Transform global = _scenery.Find("GlobalLight");
        if (global != null) _globalLight = global.GetComponent<Light2D>();
        if (!_isClear && _globalLight != null) _globalLight.color = new Color(0.6f, 0.25f, 0.3f);
    }

    /// <summary>
    /// クリアならふわふわ浮いてライトを振る。ゲームオーバーなら沈んでライトがちらついて消える。
    /// </summary>
    private void UpdateScenery()
    {
        if (_submarine == null) return;
        float time = Time.unscaledTime;
        if (_isClear)
        {
            _submarine.position = _submarineHome + new Vector3(Mathf.Sin(time * 0.6f) * 0.25f, Mathf.Sin(time * 1.1f) * 0.18f, 0f);
            if (_beam != null) _beam.transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-10f, 35f, Mathf.Sin(time * 0.7f) * 0.5f + 0.5f) - 90f);
            return;
        }

        float sink = Mathf.Min(time - _sinkStart, 12f);
        _submarine.position = _submarineHome + new Vector3(sink * 0.08f, -sink * 0.12f, 0f);
        _submarine.localEulerAngles = new Vector3(0f, 0f, -Mathf.Min(sink * 3f, 25f));
        if (_beam != null)
        {
            // ちらちらしながら、だんだん消える
            float fade = Mathf.Clamp01(1f - sink / 6f);
            float flicker = Mathf.PerlinNoise(time * 12f, 0f) > 0.35f ? 1f : 0.1f;
            _beam.intensity = _beamIntensity * fade * flicker;
        }
    }

    // ─── 動きの部品 ───

    /// <summary>
    /// 大きいところから一気に縮めて出す。
    /// </summary>
    private IEnumerator Slam(RectTransform rect, float fromScale, float duration, TMP_Text text)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, t * t);
            if (text != null) SetAlpha(text, t);
            yield return null;
        }
        rect.localScale = Vector3.one;
        if (text != null) SetAlpha(text, 1f);
    }

    /// <summary>
    /// ぽんとふくらませてから戻す。
    /// </summary>
    private IEnumerator Pop(RectTransform rect, float peak, float duration)
    {
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.localScale = baseScale * Mathf.Lerp(peak, 1f, EaseOut(t));
            yield return null;
        }
        rect.localScale = baseScale;
    }

    /// <summary>
    /// 位置をすべらせて出す（少し行きすぎて戻る）。
    /// </summary>
    private IEnumerator SlideIn(RectTransform rect, Vector2 from, Vector2 to, float duration)
    {
        if (rect == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOutBack(t));
            yield return null;
        }
        rect.anchoredPosition = to;
    }

    /// <summary>
    /// 文字をふわっと出す。
    /// </summary>
    private IEnumerator FadeText(TMP_Text text, float duration)
    {
        if (text == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(text, elapsed / duration);
            yield return null;
        }
        SetAlpha(text, 1f);
    }

    /// <summary>
    /// 秒数だけ待つ。
    /// </summary>
    private static IEnumerator Wait(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
    }

    /// <summary>
    /// 画面をゆらし始める。
    /// </summary>
    private void Shake(float power)
    {
        _shakePower = Mathf.Max(_shakePower, power);
        _shakeTime = 0.35f;
    }

    /// <summary>
    /// ゆれを進める。
    /// </summary>
    private void UpdateShake()
    {
        if (_content == null) return;
        if (_shakeTime <= 0f)
        {
            _content.anchoredPosition = _contentHome;
            _shakePower = 0f;
            return;
        }
        _shakeTime -= Time.unscaledDeltaTime;
        float strength = _shakeStrength * _shakePower * Mathf.Clamp01(_shakeTime / 0.35f);
        _content.anchoredPosition = _contentHome + Random.insideUnitCircle * strength;
    }

    /// <summary>
    /// 画面をぱっと光らせる。
    /// </summary>
    private void Flash(float alpha, Color color)
    {
        if (_flash == null) return;
        StartCoroutine(FlashRoutine(alpha, color));
    }

    /// <summary>
    /// 光を少しずつ消す。
    /// </summary>
    private IEnumerator FlashRoutine(float alpha, Color color)
    {
        float elapsed = 0f;
        const float duration = 0.35f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            color.a = alpha * (1f - elapsed / duration);
            _flash.color = color;
            yield return null;
        }
        color.a = 0f;
        _flash.color = color;
    }

    /// <summary>
    /// キラキラを四方に飛ばす。
    /// </summary>
    private void Burst(RectTransform origin, Color color, int count, float speed)
    {
        if (origin == null) return;
        Transform parent = _content != null ? _content : origin.parent;
        for (int i = 0; i < count; i++)
        {
            GameObject star = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)star.transform;
            rect.SetParent(parent, false);
            rect.position = origin.position;
            rect.sizeDelta = Vector2.one * Random.Range(24f, 48f);
            Image image = star.GetComponent<Image>();
            image.sprite = StarSprite();
            image.raycastTarget = false;
            image.color = Color.Lerp(color, Color.white, Random.Range(0f, 0.5f));
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.4f, 1.1f);
            StartCoroutine(FlyStar(rect, image, velocity, Random.Range(0.5f, 0.9f)));
        }
    }

    /// <summary>
    /// キラキラ 1 つを飛ばして、消えたら消す。
    /// </summary>
    private IEnumerator FlyStar(RectTransform rect, Image image, Vector2 velocity, float life)
    {
        float elapsed = 0f;
        Color color = image.color;
        while (elapsed < life && rect != null)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            rect.anchoredPosition += velocity * dt;
            velocity *= 1f - 3f * dt;
            rect.localEulerAngles = new Vector3(0f, 0f, elapsed * 360f);
            color.a = 1f - elapsed / life;
            image.color = color;
            yield return null;
        }
        if (rect != null) Destroy(rect.gameObject);
    }

    /// <summary>
    /// NEW RECORD の色をきらきら変える。
    /// </summary>
    private void UpdateNewRecordGlow()
    {
        if (_newRecord == null || !_newRecord.gameObject.activeSelf) return;
        float t = Time.unscaledTime;
        Color color = Color.HSVToRGB(Mathf.Repeat(t * 0.5f, 1f), 0.35f, 1f);
        color.a = _newRecord.color.a;
        _newRecord.color = color;
        _newRecord.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f + Mathf.Sin(t * 4f) * 3f);
    }

    // ─── 小さな道具 ───

    /// <summary>
    /// 文字の透明度だけ変える。
    /// </summary>
    private static void SetAlpha(TMP_Text text, float alpha)
    {
        if (text == null) return;
        Color color = text.color;
        color.a = Mathf.Clamp01(alpha);
        text.color = color;
    }

    /// <summary>
    /// まとまりの中の文字と絵の透明度をまとめて変える。
    /// </summary>
    private static void SetGroupAlpha(RectTransform root, float alpha)
    {
        if (root == null) return;
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = alpha;
    }

    /// <summary>
    /// 大きさを元に戻す。
    /// </summary>
    private static void ResetRect(RectTransform rect)
    {
        rect.localScale = Vector3.one;
    }

    /// <summary>
    /// カウント中の値を、行ごとの書き方にする。
    /// </summary>
    private string RowText(int index, int value)
    {
        switch (index)
        {
            case 2: return $"×{value / 10f:0.0}";
            case 3: return $"+{value}";
            case 4: return FormatTime(value / 100f);
            case 5: return $"+{value}";
            default: return value.ToString();
        }
    }

    /// <summary>
    /// 秒を「分:秒.百分の一秒」にする。
    /// </summary>
    private static string FormatTime(float seconds)
    {
        int total = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 100f);
        return $"{total / 6000:00}:{total % 6000 / 100:00}.{total % 100:00}";
    }

    /// <summary>
    /// はじめ速く、終わりゆっくりにする。
    /// </summary>
    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    /// <summary>
    /// 少し行きすぎてから戻る動きにする。
    /// </summary>
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    /// <summary>
    /// 十字に光る星の絵をプログラムで描く（素材は使わない）。
    /// </summary>
    private static Sprite StarSprite()
    {
        if (_starSprite != null) return _starSprite;
        const int size = 9;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Abs(x - 4);
                int dy = Mathf.Abs(y - 4);
                bool on = (dx == 0 && dy <= 4) || (dy == 0 && dx <= 4) || (dx <= 1 && dy <= 1);
                texture.SetPixel(x, y, on ? Color.white : clear);
            }
        }
        texture.Apply();
        _starSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return _starSprite;
    }
}
