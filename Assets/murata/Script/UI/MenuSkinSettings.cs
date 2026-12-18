using UnityEngine;

// ポーズ画面とタイトルの設定画面の見た目の設定
// Resources フォルダの「MenuSkinSettings」を MenuSkin が読む
[CreateAssetMenu(fileName = "MenuSkinSettings", menuName = "LUMEN/Menu Skin Settings")]
public class MenuSkinSettings : ScriptableObject
{
    [Header("枠")]
    [Tooltip("枠とボタンの絵（Kenney の Pixel UI Pack。タイトルと同じもの）")]
    [SerializeField] private Sprite _frameSprite;

    [Tooltip("枠の色")]
    [SerializeField] private Color _frameColor = new Color(0.25f, 0.33f, 0.42f, 1f);

    [Tooltip("枠のドットの大きさ（何倍で描くか）")]
    [SerializeField, Min(0.1f)] private float _pixelScale = 3f;

    [Tooltip("タイトルの設定画面の大きさ（何倍で出すか）")]
    [SerializeField, Min(0.5f)] private float _settingsScale = 1.35f;

    [Tooltip("ポーズ画面の大きさ（何倍で出すか）")]
    [SerializeField, Min(0.5f)] private float _pauseScale = 1.2f;

    [Tooltip("後ろを暗くする板の色")]
    [SerializeField] private Color _dimColor = new Color(0f, 0.02f, 0.05f, 0.8f);

    [Header("文字")]
    [Tooltip("ふつうの文字の色")]
    [SerializeField] private Color _textColor = new Color(0.85f, 0.97f, 1f, 1f);

    [Tooltip("見出しや、選んでいる項目の色")]
    [SerializeField] private Color _accentColor = new Color(1f, 0.95f, 0.6f, 1f);

    [Header("ボタン")]
    [Tooltip("ふだんのボタンの色")]
    [SerializeField] private Color _buttonNormal = new Color(0.65f, 0.72f, 0.8f, 1f);

    [Tooltip("選んでいるボタンの色")]
    [SerializeField] private Color _buttonSelected = new Color(0.75f, 1f, 1f, 1f);

    [Header("音量バー")]
    [Tooltip("音量バーの空の部分の色")]
    [SerializeField] private Color _sliderBack = new Color(0.05f, 0.12f, 0.2f, 1f);

    [Tooltip("音量バーのたまっている部分の色")]
    [SerializeField] private Color _sliderFill = new Color(0.4f, 0.95f, 1f, 1f);

    public Sprite FrameSprite => _frameSprite;
    public Color FrameColor => _frameColor;
    public float PixelScale => _pixelScale;
    public float SettingsScale => _settingsScale;
    public float PauseScale => _pauseScale;
    public Color DimColor => _dimColor;
    public Color TextColor => _textColor;
    public Color AccentColor => _accentColor;
    public Color ButtonNormal => _buttonNormal;
    public Color ButtonSelected => _buttonSelected;
    public Color SliderBack => _sliderBack;
    public Color SliderFill => _sliderFill;
}
