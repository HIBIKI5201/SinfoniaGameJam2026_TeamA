using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// タイトルの「はじめる」（名前入力）「ランキング」「あそびかた」の画面
// 画面（パネル）は再生したときにプログラムで作る。ボタンはシーンに置いたものを使う
// 上下キーの移動順も、はじめる→ランキング→あそびかた→せってい→おわる に作りなおす
public class TitleMenuExtras : MonoBehaviour
{
    [Header("ボタン")]
    [Tooltip("はじめる")]
    [SerializeField] private Button _startButton;

    [Tooltip("ランキング")]
    [SerializeField] private Button _rankingButton;

    [Tooltip("あそびかた")]
    [SerializeField] private Button _howToButton;

    [Tooltip("せってい")]
    [SerializeField] private Button _settingsButton;

    [Tooltip("おわる（右下）")]
    [SerializeField] private Button _quitButton;

    [Tooltip("設定パネル。開いている間はランキング・あそびかたを押せなくする")]
    [SerializeField] private GameObject _settingsPanel;

    [Header("パネルの見た目")]
    [Tooltip("パネルを置く Canvas")]
    [SerializeField] private Canvas _canvas;

    [Tooltip("パネルの枠の絵（9 スライス）")]
    [SerializeField] private Sprite _frameSprite;

    [Tooltip("枠の絵の色")]
    [SerializeField] private Color _frameColor = new Color(0.25f, 0.33f, 0.42f, 1f);

    [Tooltip("枠のドットの大きさ（大きいほどドットが大きく見える）")]
    [SerializeField, Min(0.1f)] private float _framePixelScale = 3f;

    [Tooltip("パネルの大きさ")]
    [SerializeField] private Vector2 _panelSize = new Vector2(1200f, 820f);

    [Tooltip("文字の色")]
    [SerializeField] private Color _textColor = new Color(0.85f, 0.97f, 1f, 1f);

    [Tooltip("見出しや自分の名前の色")]
    [SerializeField] private Color _accentColor = new Color(1f, 0.95f, 0.6f, 1f);

    [Header("あそびかた")]
    [Tooltip("あそびかたに出す文")]
    [SerializeField, TextArea(8, 20)] private string _howToText =
        "<color=#FFF299>そうさ</color>\n" +
        "WASD　　いどう\n" +
        "Space　 うつ\n" +
        "Shift　 ゆっくりうごく\n" +
        "F　　　 ライト ON / OFF\n" +
        "Esc　　 ポーズ\n" +
        "\n" +
        "<color=#FFF299>ルール</color>\n" +
        "ライトをつけると、くらやみの敵が見える。\n" +
        "でも、敵にも見つかりやすくなる。\n" +
        "気づかれずに倒すと、スコアが多くもらえる。\n" +
        "金の魚を倒すと HP が回復する。\n" +
        "奥にいるボスを倒せばクリア！";

    [Header("はじめる")]
    [Tooltip("名前を入れて「しゅっぱつ」を押したときに読みこむステージのシーン名")]
    [SerializeField] private string _stageSceneName = "TestStage1Scene";

    private GameObject _startPanel;
    private GameObject _rankingPanel;
    private GameObject _howToPanel;
    private Button _goButton;
    private Button _startBack;
    private Button _rankingClose;
    private Button _howToClose;
    private TMP_InputField _nameField;
    private bool _isLoading;
    private TextMeshProUGUI _rankingList;
    private TextMeshProUGUI _rankingStatus;

    // 開いているパネルと、閉じたあとに戻るボタン
    private GameObject _openPanel;
    private Button _returnButton;
    private Selectable _panelFirst;

    // パネルを何回開いたか（古い読みこみ結果を捨てるため）
    private int _fetchVersion;

    // あそびかたのページ（Resources の HowToPages。なければ _howToText を 1 枚で出す）
    private HowToPages _howToPages;
    private int _howToPage;
    private TextMeshProUGUI _howToPageTitle;
    private TextMeshProUGUI _howToBody;
    private TextMeshProUGUI _howToPageNumber;
    private Image[] _howToImages;
    private TextMeshProUGUI[] _howToCaptions;
    private Button _howToPrev;
    private Button _howToNext;

    /// <summary>
    /// ボタンに押したときの動きをつける。
    /// </summary>
    private void Awake()
    {
        if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
        if (_rankingButton != null) _rankingButton.onClick.AddListener(OpenRanking);
        if (_howToButton != null) _howToButton.onClick.AddListener(OpenHowTo);
    }

    /// <summary>
    /// パネルを作り、ボタンの移動順を作りなおす（TitleScreenController の Awake のあとに動かすため Start で行う）。
    /// </summary>
    private void Start()
    {
        // タイトルの BGM（シーンに SceneBgm を置いていないので、ここで流す）
        LumenSound.PlayBgm(BgmType.Title);

        // 「はじめる」は、すぐステージ選択へ行かずに名前のパネルを開く
        if (_startButton != null)
        {
            _startButton.onClick.RemoveAllListeners();
            _startButton.onClick.AddListener(OpenStart);
        }

        BuildStartPanel();
        BuildRankingPanel();
        BuildHowToPanel();
        ConfigureNavigation();
    }

    /// <summary>
    /// 選んでいる物の見張りと、Esc で閉じる処理。
    /// </summary>
    private void Update()
    {
        bool settingsOpen = _settingsPanel != null && _settingsPanel.activeSelf;
        if (_openPanel == null)
        {
            // 設定を開いている間は、ランキング・あそびかたを押せなくする
            SetInteractable(_rankingButton, !settingsOpen);
            SetInteractable(_howToButton, !settingsOpen);
            return;
        }

        if (_isLoading) return;

        // あそびかたは A/D・←/→ でページをめくる
        Keyboard pageKeys = Keyboard.current;
        if (_openPanel == _howToPanel && _howToPages != null && pageKeys != null)
        {
            if (pageKeys.aKey.wasPressedThisFrame || pageKeys.leftArrowKey.wasPressedThisFrame) TurnHowToPage(-1);
            if (pageKeys.dKey.wasPressedThisFrame || pageKeys.rightArrowKey.wasPressedThisFrame) TurnHowToPage(1);
        }

        bool typing = _nameField != null && _nameField.isFocused;
        Keyboard keyboard = Keyboard.current;
        if (!typing && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            ClosePanel();
            return;
        }

        // 名前の欄は W/S で文字を打てるように上下移動を切ってあるので、入力していないときだけ自分で動かす
        EventSystem current = EventSystem.current;
        if (!typing && keyboard != null && current != null && _nameField != null &&
            current.currentSelectedGameObject == _nameField.gameObject &&
            (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
             keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
        {
            bool down = keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
            (down ? _goButton : _startBack).Select();
        }

        // 背景をクリックして選択が外れたら、パネルの中へ戻す
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null || !selected.transform.IsChildOf(_openPanel.transform))
            {
                _panelFirst.Select();
            }
        }
    }

    /// <summary>
    /// 名前を入れるパネルを開いて、すぐ文字を打てるようにする。
    /// </summary>
    private void OpenStart()
    {
        if (_isLoading) return;
        _nameField.SetTextWithoutNotify(RankingStore.HasPlayerName ? RankingStore.PlayerName : "");
        OpenPanel(_startPanel, _startButton, _nameField);
        _nameField.ActivateInputField();
    }

    /// <summary>
    /// 名前を保存して、ステージを読みこむ。名前が空なら欄に戻す。
    /// </summary>
    private void StartGame()
    {
        if (_isLoading) return;

        string cleaned = RankingStore.CleanName(_nameField.text);
        if (string.IsNullOrEmpty(cleaned))
        {
            LumenSound.PlaySe(SeType.UiCancel);
            _nameField.Select();
            _nameField.ActivateInputField();
            return;
        }

        RankingStore.PlayerName = cleaned;
        _isLoading = true;
        _goButton.interactable = false;
        _startBack.interactable = false;
        _nameField.interactable = false;
        LumenSound.PlaySe(SeType.UiDecide, UiSound.MinInterval);
        SceneManager.LoadScene(_stageSceneName);
    }

    /// <summary>
    /// ランキングを開いて、読みこみを始める。
    /// </summary>
    private void OpenRanking()
    {
        _rankingList.text = "";
        _rankingStatus.text = "よみこみちゅう…";
        OpenPanel(_rankingPanel, _rankingButton, _rankingClose);

        int version = ++_fetchVersion;
        RankingStore.Fetch((entries, online) =>
        {
            // 閉じたあとや、開きなおしたあとに届いた結果は使わない
            if (this == null || version != _fetchVersion || _openPanel != _rankingPanel) return;
            ShowRanking(entries, online);
        });
    }

    /// <summary>
    /// あそびかたを開く。
    /// </summary>
    private void OpenHowTo()
    {
        _howToPage = 0;
        ShowHowToPage();
        OpenPanel(_howToPanel, _howToButton, _howToClose);
    }

    /// <summary>
    /// あそびかたのページを前後にめくる。端より先へは行かない。
    /// </summary>
    private void TurnHowToPage(int step)
    {
        if (_howToPages == null) return;
        int next = Mathf.Clamp(_howToPage + step, 0, _howToPages.Pages.Length - 1);
        if (next == _howToPage) return;
        _howToPage = next;
        ShowHowToPage();
        LumenSound.PlaySe(SeType.UiMove);
        _howToClose.Select();
    }

    /// <summary>
    /// 今のページの見出し・絵・文を出す。
    /// </summary>
    private void ShowHowToPage()
    {
        if (_howToPages == null || _howToPages.Pages.Length == 0) return;

        HowToPages.Page page = _howToPages.Pages[_howToPage];
        int count = _howToPages.Pages.Length;
        _howToPageTitle.text = page.Title;
        _howToBody.text = page.Body;
        _howToPageNumber.text = $"{_howToPage + 1} / {count}";

        // 絵を左右まんなかにならべる
        int imageCount = 0;
        if (page.Images != null)
        {
            foreach (Sprite sprite in page.Images)
            {
                if (sprite != null) imageCount++;
            }
        }
        int slot = 0;
        for (int i = 0; i < _howToImages.Length; i++)
        {
            Sprite sprite = null;
            string caption = "";
            while (page.Images != null && slot < page.Images.Length && sprite == null)
            {
                sprite = page.Images[slot];
                caption = page.Captions != null && slot < page.Captions.Length ? page.Captions[slot] : "";
                slot++;
            }

            bool show = sprite != null;
            _howToImages[i].gameObject.SetActive(show);
            _howToCaptions[i].gameObject.SetActive(show);
            if (!show) continue;

            float x = (i - (imageCount - 1) * 0.5f) * 270f;
            _howToImages[i].sprite = sprite;
            ((RectTransform)_howToImages[i].transform).anchoredPosition = new Vector2(x, 140f);
            _howToCaptions[i].text = caption;
            ((RectTransform)_howToCaptions[i].transform).anchoredPosition = new Vector2(x, 35f);
        }

        // 絵がないページは、文を上に詰める
        RectTransform body = (RectTransform)_howToBody.transform;
        body.anchoredPosition = new Vector2(0f, imageCount > 0 ? -115f : 50f);
        body.sizeDelta = new Vector2(1040f, imageCount > 0 ? 250f : 440f);

        _howToPrev.gameObject.SetActive(_howToPage > 0);
        _howToNext.gameObject.SetActive(_howToPage < count - 1);
    }

    /// <summary>
    /// パネルを出して、後ろのボタンを押せなくする。
    /// </summary>
    private void OpenPanel(GameObject panel, Button returnButton, Selectable first)
    {
        _openPanel = panel;
        _returnButton = returnButton;
        _panelFirst = first;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        SetMainInteractable(false);
        first.Select();
        LumenSound.PlaySe(SeType.UiDecide, UiSound.MinInterval);
    }

    /// <summary>
    /// 開いているパネルを閉じて、開いたボタンに戻る。
    /// </summary>
    private void ClosePanel()
    {
        if (_openPanel == null) return;
        _openPanel.SetActive(false);
        _openPanel = null;
        _fetchVersion++;
        SetMainInteractable(true);
        if (_returnButton != null) _returnButton.Select();
    }

    /// <summary>
    /// 読みこんだランキングを並べる。自分の名前は色を変える。
    /// </summary>
    private void ShowRanking(List<RankingStore.Entry> entries, bool online)
    {
        _rankingStatus.text = online ? "オンライン ランキング" : (RankingStore.UseOnline ? "つながらないので、この PC の記録" : "この PC の記録");
        if (entries.Count == 0)
        {
            _rankingList.text = "まだ記録がない";
            return;
        }

        string me = RankingStore.PlayerName;
        string accent = ColorUtility.ToHtmlStringRGB(_accentColor);
        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < entries.Count; i++)
        {
            string name = entries[i].Name.Replace("<", "").Replace(">", "");
            string line = $"{i + 1,2}.<pos=12%>{name}<pos=70%>{entries[i].Score,8}";
            builder.Append(entries[i].Name == me ? $"<color=#{accent}>{line}</color>" : line).Append('\n');
        }
        _rankingList.text = builder.ToString();
    }

    /// <summary>
    /// 名前の入力が終わったら整えて、「しゅっぱつ」を選ぶ。
    /// </summary>
    private void OnNameEndEdit(string text)
    {
        if (_isLoading) return;
        string cleaned = RankingStore.CleanName(text);
        _nameField.SetTextWithoutNotify(cleaned);

        // 空のまま Enter を押したときは、欄に残す
        if (string.IsNullOrEmpty(cleaned)) return;
        if (_openPanel == _startPanel) _goButton.Select();
    }

    /// <summary>
    /// 名前の欄で Enter を押したら、そのまま始める。
    /// </summary>
    private void OnNameSubmit(string text)
    {
        if (_openPanel == _startPanel) StartGame();
    }

    /// <summary>
    /// 「はじめる」を押したときの、名前を入れるパネルを作る。
    /// </summary>
    private void BuildStartPanel()
    {
        RectTransform frame = CreatePanel("StartPanel", out _startPanel);
        frame.sizeDelta = new Vector2(_panelSize.x, 640f);
        CreateText(frame, "なまえを入れてね", 60, new Vector2(0f, 220f), new Vector2(1000f, 90f), _accentColor, TextAlignmentOptions.Center);
        CreateText(frame, "ランキングにのる名前（10 文字まで）", 30, new Vector2(0f, 150f), new Vector2(1000f, 44f), _textColor * 0.8f, TextAlignmentOptions.Center);
        _nameField = CreateNameField(frame, new Vector2(0f, 50f), new Vector2(640f, 84f));

        _goButton = CreateCloseButton(frame);
        ((RectTransform)_goButton.transform).anchoredPosition = new Vector2(0f, -95f);
        _goButton.transform.localScale = Vector3.one * 1.5f;
        _goButton.onClick.RemoveAllListeners();
        _goButton.onClick.AddListener(StartGame);
        SetLabel(_goButton, "しゅっぱつ！");

        _startBack = CreateCloseButton(frame);
        ((RectTransform)_startBack.transform).anchoredPosition = new Vector2(0f, -225f);
        _startBack.transform.localScale = Vector3.one;
        SetLabel(_startBack, "もどる");

        // 名前の欄は、W/S を文字として打てるように上下移動を切る（Update で動かす）
        _nameField.navigation = new Navigation { mode = Navigation.Mode.None };
        SetNavigation(_goButton, _nameField, _startBack);
        SetNavigation(_startBack, _goButton, _nameField);
        _startPanel.SetActive(false);
    }

    /// <summary>
    /// ランキングのパネルを作る。
    /// </summary>
    private void BuildRankingPanel()
    {
        RectTransform frame = CreatePanel("RankingPanel", out _rankingPanel);
        CreateText(frame, "ランキング", 64, new Vector2(0f, 340f), new Vector2(1000f, 90f), _accentColor, TextAlignmentOptions.Center);
        _rankingStatus = CreateText(frame, "", 30, new Vector2(0f, 280f), new Vector2(1000f, 44f), _textColor * 0.8f, TextAlignmentOptions.Center);

        _rankingList = CreateText(frame, "", 40, new Vector2(0f, -20f), new Vector2(900f, 540f), _textColor, TextAlignmentOptions.TopLeft);
        _rankingList.lineSpacing = 4f;

        _rankingClose = CreateCloseButton(frame);
        SetNavigation(_rankingClose, _rankingClose, _rankingClose);
        _rankingPanel.SetActive(false);
    }

    /// <summary>
    /// ボタンの文字を変える。
    /// </summary>
    private static void SetLabel(Button button, string text)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = text;
    }

    /// <summary>
    /// あそびかたのパネルを作る。
    /// </summary>
    private void BuildHowToPanel()
    {
        RectTransform frame = CreatePanel("HowToPanel", out _howToPanel);
        CreateText(frame, "あそびかた", 64, new Vector2(0f, 340f), new Vector2(1000f, 90f), _accentColor, TextAlignmentOptions.Center);
        _howToClose = CreateCloseButton(frame);
        SetNavigation(_howToClose, _howToClose, _howToClose);

        _howToPages = Resources.Load<HowToPages>("HowToPages");
        if (_howToPages == null || _howToPages.Pages.Length == 0)
        {
            // ページがないときは、前と同じ 1 枚の文
            _howToPages = null;
            CreateText(frame, _howToText, 38, new Vector2(0f, -20f), new Vector2(1000f, 560f), _textColor, TextAlignmentOptions.TopLeft);
            _howToPanel.SetActive(false);
            return;
        }

        _howToPageTitle = CreateText(frame, "", 48, new Vector2(0f, 262f), new Vector2(1000f, 70f), Color.white, TextAlignmentOptions.Center);

        // 絵は 1 ページ 4 枚まで
        _howToImages = new Image[4];
        _howToCaptions = new TextMeshProUGUI[4];
        for (int i = 0; i < _howToImages.Length; i++)
        {
            GameObject imageObject = new GameObject($"Image{i}", typeof(RectTransform), typeof(Image));
            RectTransform imageRect = (RectTransform)imageObject.transform;
            imageRect.SetParent(frame, false);
            imageRect.sizeDelta = new Vector2(230f, 150f);
            Image image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            _howToImages[i] = image;
            _howToCaptions[i] = CreateText(frame, "", 28, Vector2.zero, new Vector2(260f, 40f), _accentColor, TextAlignmentOptions.Center);
        }

        _howToBody = CreateText(frame, "", 34, Vector2.zero, new Vector2(1040f, 250f), _textColor, TextAlignmentOptions.TopLeft);
        _howToBody.lineSpacing = 12f;
        _howToPageNumber = CreateText(frame, "", 30, new Vector2(0f, -268f), new Vector2(300f, 44f), _textColor * 0.8f, TextAlignmentOptions.Center);

        // マウスでもめくれるように、左右にボタンを置く（キーは A/D・←/→）
        _howToPrev = CreateCloseButton(frame);
        ((RectTransform)_howToPrev.transform).anchoredPosition = new Vector2(-400f, -340f);
        _howToPrev.onClick.RemoveAllListeners();
        _howToPrev.onClick.AddListener(() => TurnHowToPage(-1));
        SetLabel(_howToPrev, "＜ まえ");
        _howToPrev.navigation = new Navigation { mode = Navigation.Mode.None };

        _howToNext = CreateCloseButton(frame);
        ((RectTransform)_howToNext.transform).anchoredPosition = new Vector2(400f, -340f);
        _howToNext.onClick.RemoveAllListeners();
        _howToNext.onClick.AddListener(() => TurnHowToPage(1));
        SetLabel(_howToNext, "つぎ ＞");
        _howToNext.navigation = new Navigation { mode = Navigation.Mode.None };

        _howToPanel.SetActive(false);
    }

    /// <summary>
    /// 画面全体を暗くする板と、まんなかの枠を作る。枠を返す。
    /// </summary>
    private RectTransform CreatePanel(string name, out GameObject root)
    {
        root = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.SetParent(_canvas.transform, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0f, 0.02f, 0.05f, 0.75f);

        GameObject frameObject = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        RectTransform frame = (RectTransform)frameObject.transform;
        frame.SetParent(rootRect, false);
        frame.sizeDelta = _panelSize;
        Image image = frameObject.GetComponent<Image>();
        image.sprite = _frameSprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / _framePixelScale;
        image.color = _frameColor;
        return frame;
    }

    /// <summary>
    /// 文字を作る。
    /// </summary>
    private TextMeshProUGUI CreateText(RectTransform parent, string text, float size, Vector2 position, Vector2 boxSize, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = boxSize;
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.richText = true;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>
    /// 名前を入れる欄を作る。
    /// </summary>
    private TMP_InputField CreateNameField(RectTransform parent, Vector2 position, Vector2 boxSize)
    {
        GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        go.name = "NameField";
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = boxSize;

        Image background = go.GetComponent<Image>();
        background.sprite = _frameSprite;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 1f / (_framePixelScale * 0.6f);
        background.color = Color.white;

        TMP_InputField field = go.GetComponent<TMP_InputField>();
        field.characterLimit = 10;
        field.pointSize = 40f;
        field.textComponent.color = new Color(0.05f, 0.1f, 0.15f, 1f);
        field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
        if (field.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "なまえを入れてね";
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.color = new Color(0.1f, 0.15f, 0.2f, 0.5f);
        }

        ColorBlock colors = field.colors;
        colors.normalColor = new Color(0.65f, 0.72f, 0.8f, 1f);
        colors.highlightedColor = new Color(0.75f, 1f, 1f, 1f);
        colors.selectedColor = new Color(0.75f, 1f, 1f, 1f);
        field.colors = colors;

        field.onEndEdit.AddListener(OnNameEndEdit);
        field.onSubmit.AddListener(OnNameSubmit);
        return field;
    }

    /// <summary>
    /// 「とじる」ボタンを、せっていのボタンをまねして作る。
    /// </summary>
    private Button CreateCloseButton(RectTransform parent)
    {
        Button template = _settingsButton != null ? _settingsButton : _startButton;
        Button button = Instantiate(template, parent);
        button.name = "Close";
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -340f);
        rect.localScale = Vector3.one * 1.2f;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(ClosePanel);
        button.interactable = true;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = "とじる";
            label.color = Color.white;
        }
        return button;
    }

    /// <summary>
    /// メインのボタンの上下キーでの移動順を決める。
    /// </summary>
    private void ConfigureNavigation()
    {
        List<Selectable> order = new List<Selectable>();
        foreach (Button button in new[] { _startButton, _rankingButton, _howToButton, _settingsButton, _quitButton })
        {
            if (button != null) order.Add(button);
        }
        for (int i = 0; i < order.Count; i++)
        {
            SetNavigation(order[i], order[(i + order.Count - 1) % order.Count], order[(i + 1) % order.Count]);
        }
    }

    /// <summary>
    /// 上と下で選ぶ物を決める。
    /// </summary>
    private static void SetNavigation(Selectable selectable, Selectable up, Selectable down)
    {
        if (selectable == null) return;
        selectable.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down
        };
    }

    /// <summary>
    /// メインのボタンをまとめて押せる・押せないにする。
    /// </summary>
    private void SetMainInteractable(bool value)
    {
        SetInteractable(_startButton, value);
        SetInteractable(_rankingButton, value);
        SetInteractable(_howToButton, value);
        SetInteractable(_settingsButton, value);
        SetInteractable(_quitButton, value);
    }

    /// <summary>
    /// 押せる・押せないを、変わるときだけ切りかえる。
    /// </summary>
    private static void SetInteractable(Selectable selectable, bool value)
    {
        if (selectable != null && selectable.interactable != value) selectable.interactable = value;
    }
}
