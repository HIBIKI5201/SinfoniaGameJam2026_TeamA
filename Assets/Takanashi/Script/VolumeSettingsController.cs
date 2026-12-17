using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// BGMと効果音の音量スライダーを、SonorityのAudioMixerへ接続する。
/// タイトル画面の設定パネルと、ポーズメニューの両方で同じスクリプトを使う。
/// パネルを閉じている間も保存値を適用できるよう、パネルの外のGameObjectに付ける。
/// </summary>
public class VolumeSettingsController : MonoBehaviour
{
    private const string BgmVolumePlayerPrefsKey = "LUMEN.BgmVolume";
    private const string SeVolumePlayerPrefsKey = "LUMEN.SeVolume";
    private const float DefaultVolume = 1f;
    private const float MinimumDecibels = -80f;
    private const float MinimumLinearVolume = 0.0001f;

    [SerializeField] private AudioMixer _audioMixer;
    [SerializeField] private Slider _bgmVolumeSlider;
    [SerializeField] private TMP_Text _bgmVolumeValueText;
    [SerializeField] private Slider _seVolumeSlider;
    [SerializeField] private TMP_Text _seVolumeValueText;
    [SerializeField] private string _bgmVolumeParameter = "BGM_Volume";
    [SerializeField] private string _seVolumeParameter = "SE_Volume";
    [SerializeField] private Button _closeButton;

    private bool _hasLoggedBgmParameterError;
    private bool _hasLoggedSeParameterError;

    /// <summary>BGM音量スライダー。ポーズメニューの選択順設定に使う。</summary>
    public Slider BgmVolumeSlider => _bgmVolumeSlider;

    /// <summary>効果音音量スライダー。ポーズメニューの選択順設定に使う。</summary>
    public Slider SeVolumeSlider => _seVolumeSlider;

    private void Awake()
    {
        if (_audioMixer == null || _bgmVolumeSlider == null || _seVolumeSlider == null ||
            string.IsNullOrWhiteSpace(_bgmVolumeParameter) ||
            string.IsNullOrWhiteSpace(_seVolumeParameter))
        {
            Debug.LogError("VolumeSettingsControllerのAudioMixer、スライダー、またはパラメーター名がInspectorで設定されていません。", this);
            enabled = false;
            return;
        }

        ConfigureSlider(_bgmVolumeSlider);
        ConfigureSlider(_seVolumeSlider);
        _bgmVolumeSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
        _seVolumeSlider.onValueChanged.AddListener(OnSeVolumeChanged);
        ConfigureNavigation();
    }

    private void Start()
    {
        // 以前の全体音量が残っていると二重に小さくなるため、全体音量は通常へ戻す。
        AudioListener.volume = 1f;

        // AudioMixerへの反映は、初期化が終わるStartで行う。
        float bgmVolume = LoadVolume(
            BgmVolumePlayerPrefsKey,
            _bgmVolumeParameter,
            ref _hasLoggedBgmParameterError);
        _bgmVolumeSlider.SetValueWithoutNotify(bgmVolume);
        ApplyVolume(
            _bgmVolumeParameter,
            BgmVolumePlayerPrefsKey,
            _bgmVolumeValueText,
            bgmVolume,
            false,
            ref _hasLoggedBgmParameterError);

        float seVolume = LoadVolume(
            SeVolumePlayerPrefsKey,
            _seVolumeParameter,
            ref _hasLoggedSeParameterError);
        _seVolumeSlider.SetValueWithoutNotify(seVolume);
        ApplyVolume(
            _seVolumeParameter,
            SeVolumePlayerPrefsKey,
            _seVolumeValueText,
            seVolume,
            false,
            ref _hasLoggedSeParameterError);
    }

    private void OnDestroy()
    {
        if (_bgmVolumeSlider != null)
        {
            _bgmVolumeSlider.onValueChanged.RemoveListener(OnBgmVolumeChanged);
        }

        if (_seVolumeSlider != null)
        {
            _seVolumeSlider.onValueChanged.RemoveListener(OnSeVolumeChanged);
        }
    }

    /// <summary>
    /// BGMと効果音のスライダーを操作できるかどうかを切り替える。
    /// タイトルへ戻る遷移中など、二重操作を防ぎたいときに使う。
    /// </summary>
    /// <param name="isInteractable">操作できる場合はtrue、できない場合はfalse。</param>
    public void SetInteractable(bool isInteractable)
    {
        if (_bgmVolumeSlider != null)
        {
            _bgmVolumeSlider.interactable = isInteractable;
        }

        if (_seVolumeSlider != null)
        {
            _seVolumeSlider.interactable = isInteractable;
        }
    }

    private void OnBgmVolumeChanged(float volume)
    {
        ApplyVolume(
            _bgmVolumeParameter,
            BgmVolumePlayerPrefsKey,
            _bgmVolumeValueText,
            volume,
            true,
            ref _hasLoggedBgmParameterError);
    }

    private void OnSeVolumeChanged(float volume)
    {
        ApplyVolume(
            _seVolumeParameter,
            SeVolumePlayerPrefsKey,
            _seVolumeValueText,
            volume,
            true,
            ref _hasLoggedSeParameterError);
    }

    private float LoadVolume(
        string playerPrefsKey,
        string parameterName,
        ref bool hasLoggedParameterError)
    {
        if (PlayerPrefs.HasKey(playerPrefsKey))
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(playerPrefsKey, DefaultVolume));
        }

        // 初回はSonority側で調整したミキサーの音量を、そのままスライダーへ反映する。
        if (_audioMixer.GetFloat(parameterName, out float decibels))
        {
            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        }

        LogParameterError(parameterName, ref hasLoggedParameterError);
        return DefaultVolume;
    }

    private void ApplyVolume(
        string parameterName,
        string playerPrefsKey,
        TMP_Text valueText,
        float volume,
        bool shouldSave,
        ref bool hasLoggedParameterError)
    {
        float clampedVolume = Mathf.Clamp01(volume);

        // スライダーの0〜1を、AudioMixerのデシベルへ変換する。
        // 例: 1.0は0dB、0.5は約-6dB、0は-80dBでほぼ無音になる。
        float decibels = clampedVolume <= MinimumLinearVolume
            ? MinimumDecibels
            : Mathf.Log10(clampedVolume) * 20f;

        if (!_audioMixer.SetFloat(parameterName, decibels))
        {
            LogParameterError(parameterName, ref hasLoggedParameterError);
        }

        if (valueText != null)
        {
            valueText.text = $"{Mathf.RoundToInt(clampedVolume * 100f)}%";
        }

        if (shouldSave)
        {
            PlayerPrefs.SetFloat(playerPrefsKey, clampedVolume);
            PlayerPrefs.Save();
        }
    }

    private void LogParameterError(string parameterName, ref bool hasLoggedParameterError)
    {
        if (hasLoggedParameterError)
        {
            return;
        }

        hasLoggedParameterError = true;
        Debug.LogError(
            $"AudioMixerに公開パラメーター「{parameterName}」がありません。Exposed Parametersの名前とInspectorのパラメーター名を一致させてください。",
            this);
    }

    private void ConfigureSlider(Slider slider)
    {
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private void ConfigureNavigation()
    {
        // タイトル設定では「とじる」まで循環できるようにする。
        // ポーズメニューではClose Buttonを空欄にし、PauseMenuController側で順番を決める。
        if (_closeButton == null)
        {
            return;
        }

        SetNavigation(_bgmVolumeSlider, _closeButton, _seVolumeSlider);
        SetNavigation(_seVolumeSlider, _bgmVolumeSlider, _closeButton);
        SetNavigation(_closeButton, _seVolumeSlider, _bgmVolumeSlider);
    }

    private void SetNavigation(Selectable selectable, Selectable previous, Selectable next)
    {
        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnLeft = previous;
        navigation.selectOnRight = next;
        navigation.selectOnUp = previous;
        navigation.selectOnDown = next;
        selectable.navigation = navigation;
    }
}
