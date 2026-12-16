using UnityEngine;
using UnityEngine.UI;

public class AlertGaugeUI : MonoBehaviour
{
    [SerializeField]Slider _gaugeSlider;
    [SerializeField] Image _gaugeFillImage;

    [Header("ゲージが0の時は隠す")]
    [SerializeField]GameObject _gaugeRoot;

    public void UpdateGauge(float normalizedValue)
    {
        if(_gaugeSlider != null ) _gaugeSlider.value = normalizedValue;

        if(_gaugeFillImage != null) _gaugeFillImage.fillAmount = normalizedValue;

        if (_gaugeRoot != null) _gaugeRoot.SetActive(normalizedValue > 0f);
    }
}
