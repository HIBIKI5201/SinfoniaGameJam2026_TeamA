using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ポーズ画面（PauseMenuController）とタイトルの設定画面（TitleScreenController）の見た目を整える
// シーンに置く必要はない。シーンを読みこんだときに自動で付いて、今あるボタンと音量バーを並べなおす
// ・枠と見出し、「BGM」「効果音」の名前と % を出す
// ・音量バーは ←→ / A・D で動かせるようにする（前は横キーで別の項目に移ってしまっていた）
// ・タイトルの設定画面は Esc でも閉じる
// 押したときの動き（再開・タイトルへ・閉じる）は、髙梨のスクリプトのまま
public class MenuSkin : MonoBehaviour
{
    // 1 行分の音量バー
    private class SliderRow
    {
        public Slider Slider;
        public TextMeshProUGUI Label;
        public TextMeshProUGUI Value;
    }

    private static MenuSkinSettings _settings;

    private readonly List<SliderRow> _rows = new List<SliderRow>();
    private GameObject _panel;
    private Button _escapeButton;

    /// <summary>
    /// シーンを読みこむたびに、ポーズ画面と設定画面を探すように登録する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// 読みこんだシーンのポーズ画面と設定画面を整える。
    /// </summary>
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_settings == null) _settings = Resources.Load<MenuSkinSettings>("MenuSkinSettings");
        if (_settings == null || _settings.FrameSprite == null) return;

        foreach (PauseMenuController pause in FindObjectsByType<PauseMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pause.GetComponent<MenuSkin>() == null) pause.gameObject.AddComponent<MenuSkin>().SkinPause(pause);
        }
        foreach (TitleScreenController title in FindObjectsByType<TitleScreenController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (title.GetComponent<MenuSkin>() == null) title.gameObject.AddComponent<MenuSkin>().SkinTitleSettings(title);
        }
    }

    /// <summary>
    /// ポーズ画面を「つづける → BGM → 効果音 → タイトルへ」の順に並べなおす。
    /// </summary>
    private void SkinPause(PauseMenuController pause)
    {
        GameObject panel = GetField<GameObject>(pause, "_pausePanel");
        Button resume = GetField<Button>(pause, "_resumeButton");
        Button title = GetField<Button>(pause, "_titleButton");
        VolumeSettingsController volume = GetField<VolumeSettingsController>(pause, "_volumeSettings");
        if (panel == null || resume == null || title == null || volume == null) return;

        _panel = panel;
        RectTransform frame = BuildFrame(panel, new Vector2(860f, 720f));
        frame.localScale = Vector3.one * _settings.PauseScale;
        CreateText(frame, "ポーズ", 72, new Vector2(0f, 280f), new Vector2(700f, 100f), _settings.AccentColor, TextAlignmentOptions.Center);

        StyleButton(resume, frame, "つづける", new Vector2(0f, 160f), 1.15f);
        AddSliderRow(volume.BgmVolumeSlider, frame, "BGM", 40f);
        AddSliderRow(volume.SeVolumeSlider, frame, "効果音", -60f);
        StyleButton(title, frame, "タイトルにもどる", new Vector2(0f, -185f), 1f);
        CreateText(frame, "W/S：えらぶ　A/D：音量　Esc：つづける", 28, new Vector2(0f, -295f), new Vector2(800f, 44f), _settings.TextColor * 0.75f, TextAlignmentOptions.Center);

        SetVerticalNavigation(resume, volume.BgmVolumeSlider, volume.SeVolumeSlider, title);
    }

    /// <summary>
    /// タイトルの設定画面を「BGM → 効果音 → もどる」の順に並べなおす。
    /// </summary>
    private void SkinTitleSettings(TitleScreenController title)
    {
        GameObject panel = GetField<GameObject>(title, "_settingsPanel");
        Button close = GetField<Button>(title, "_settingsCloseButton");
        VolumeSettingsController volume = panel != null ? FindFirstObjectByType<VolumeSettingsController>(FindObjectsInactive.Include) : null;
        if (panel == null || close == null || volume == null) return;

        _panel = panel;
        _escapeButton = close;
        RectTransform frame = BuildFrame(panel, new Vector2(860f, 620f));
        frame.localScale = Vector3.one * _settings.SettingsScale;
        CreateText(frame, "せってい", 72, new Vector2(0f, 230f), new Vector2(700f, 100f), _settings.AccentColor, TextAlignmentOptions.Center);

        AddSliderRow(volume.BgmVolumeSlider, frame, "BGM", 90f);
        AddSliderRow(volume.SeVolumeSlider, frame, "効果音", -10f);
        StyleButton(close, frame, "もどる", new Vector2(0f, -145f), 1f);
        CreateText(frame, "W/S：えらぶ　A/D：音量　Esc：もどる", 28, new Vector2(0f, -245f), new Vector2(800f, 44f), _settings.TextColor * 0.75f, TextAlignmentOptions.Center);

        SetVerticalNavigation(volume.BgmVolumeSlider, volume.SeVolumeSlider, close);
    }

    /// <summary>
    /// % の表示と、選んでいる行の色を毎フレーム合わせる。タイトルの設定画面は Esc で閉じる。
    /// </summary>
    private void Update()
    {
        if (_panel == null || !_panel.activeInHierarchy) return;

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        foreach (SliderRow row in _rows)
        {
            string value = $"{Mathf.RoundToInt(row.Slider.normalizedValue * 100f)}%";
            if (row.Value.text != value) row.Value.text = value;
            Color color = selected == row.Slider.gameObject ? _settings.AccentColor : _settings.TextColor;
            row.Label.color = color;
            row.Value.color = color;
        }

        Keyboard keyboard = Keyboard.current;
        if (_escapeButton != null && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            _escapeButton.onClick.Invoke();
        }
    }

    /// <summary>
    /// 後ろを暗くして、まんなかに枠を置く。中身はこの枠の上に並べなおす。
    /// </summary>
    private static RectTransform BuildFrame(GameObject panel, Vector2 size)
    {
        Image dim = panel.GetComponent<Image>();
        if (dim == null) dim = panel.AddComponent<Image>();
        dim.sprite = null;
        dim.color = _settings.DimColor;

        GameObject frameObject = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        RectTransform frame = (RectTransform)frameObject.transform;
        frame.SetParent(panel.transform, false);
        frame.SetAsFirstSibling();
        frame.sizeDelta = size;
        Image image = frameObject.GetComponent<Image>();
        image.sprite = _settings.FrameSprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / _settings.PixelScale;
        image.color = _settings.FrameColor;
        image.raycastTarget = false;
        return frame;
    }

    /// <summary>
    /// ボタンを枠の中へ移して、タイトルと同じ絵・色・文字にする。
    /// </summary>
    private static void StyleButton(Button button, RectTransform frame, string text, Vector2 position, float scale)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.SetParent(frame, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(440f, 84f);
        rect.localScale = Vector3.one * scale;

        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = _settings.FrameSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / _settings.PixelScale;
            image.color = Color.white;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = _settings.ButtonNormal;
        colors.highlightedColor = _settings.ButtonSelected;
        colors.selectedColor = _settings.ButtonSelected;
        colors.pressedColor = _settings.ButtonSelected * 0.8f;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = text;
            label.fontSize = 40f;
            label.enableAutoSizing = false;
            label.color = new Color(0.05f, 0.1f, 0.15f, 1f);
            label.alignment = TextAlignmentOptions.Center;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// 音量バーを枠の中へ移して太くし、左に名前・右に % を付ける。
    /// </summary>
    private void AddSliderRow(Slider slider, RectTransform frame, string name, float y)
    {
        if (slider == null) return;

        RectTransform rect = (RectTransform)slider.transform;
        rect.SetParent(frame, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(60f, y);
        rect.sizeDelta = new Vector2(420f, 30f);
        rect.localScale = Vector3.one;

        // バーの色
        Image back = slider.transform.Find("Background")?.GetComponent<Image>();
        if (back != null) back.color = _settings.SliderBack;
        if (slider.fillRect != null)
        {
            Image fill = slider.fillRect.GetComponent<Image>();
            if (fill != null) fill.color = _settings.SliderFill;
        }
        if (slider.handleRect != null)
        {
            slider.handleRect.sizeDelta = new Vector2(30f, 22f);
            Image handle = slider.handleRect.GetComponent<Image>();
            if (handle != null) handle.color = Color.white;
        }

        ColorBlock colors = slider.colors;
        colors.normalColor = new Color(0.8f, 0.85f, 0.9f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = _settings.AccentColor;
        slider.colors = colors;

        SliderRow row = new SliderRow
        {
            Slider = slider,
            Label = CreateText(frame, name, 40, new Vector2(-270f, y), new Vector2(200f, 60f), _settings.TextColor, TextAlignmentOptions.MidlineLeft),
            Value = CreateText(frame, "", 36, new Vector2(345f, y), new Vector2(120f, 60f), _settings.TextColor, TextAlignmentOptions.MidlineRight),
        };
        _rows.Add(row);
    }

    /// <summary>
    /// 上下キーでの移動順を決める（最後の次は最初に戻る）。横キーは音量バーを動かすために空けておく。
    /// </summary>
    private static void SetVerticalNavigation(params Selectable[] order)
    {
        for (int i = 0; i < order.Length; i++)
        {
            if (order[i] == null) continue;
            order[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = order[(i - 1 + order.Length) % order.Length],
                selectOnDown = order[(i + 1) % order.Length],
            };
        }
    }

    /// <summary>
    /// 文字を作る。
    /// </summary>
    private static TextMeshProUGUI CreateText(RectTransform parent, string text, float size, Vector2 position, Vector2 boxSize, Color color, TextAlignmentOptions alignment)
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
        label.raycastTarget = false;
        return label;
    }

    /// <summary>
    /// ほかの人のスクリプトの、Inspector で入れた参照を読む（そのスクリプトを書きかえないため）。
    /// </summary>
    private static T GetField<T>(object target, string fieldName) where T : class
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null ? field.GetValue(target) as T : null;
    }
}
