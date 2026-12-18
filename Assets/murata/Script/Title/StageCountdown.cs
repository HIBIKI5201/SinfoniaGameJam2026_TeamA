using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// ステージが始まる前の「3・2・1・GO!」
// GameFlowController のあるシーン（ステージ）を読みこむと、自動で出てくる。シーンに置く必要はない
// カウント中は時間を止めて、自機の移動・射撃・ライトも止める。ポーズ中はカウントも止まる
public class StageCountdown : MonoBehaviour
{
    // カウントする数
    private const int CountFrom = 3;

    // 1 つの数字を出す秒数
    private const float StepSeconds = 1f;

    // 「GO!」を出す秒数
    private const float GoSeconds = 0.7f;

    private static readonly Color NumberColor = new Color(0.6f, 1f, 1f, 1f);
    private static readonly Color GoColor = new Color(1f, 0.95f, 0.6f, 1f);

    private TextMeshProUGUI _label;
    private PauseMenuController _pause;
    private readonly List<Behaviour> _stopped = new List<Behaviour>();
    private bool _counting;

    /// <summary>
    /// シーンが読みこまれたときに呼ばれるように登録する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// ステージのシーンなら、カウントダウンを作る。
    /// </summary>
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<GameFlowController>() == null) return;
        if (FindFirstObjectByType<StageCountdown>() != null) return;
        new GameObject("StageCountdown").AddComponent<StageCountdown>();
    }

    /// <summary>
    /// 自機の操作を止めて、表示を作り、カウントを始める。
    /// </summary>
    private void Start()
    {
        _pause = FindFirstObjectByType<PauseMenuController>();
        StopPlayer();
        BuildLabel();
        _counting = true;
        Time.timeScale = 0f;
        StartCoroutine(CountRoutine());
    }

    /// <summary>
    /// ほかのスクリプトが時間を戻しても、カウント中は止めておく。
    /// </summary>
    private void Update()
    {
        if (_counting && !IsPaused()) Time.timeScale = 0f;
    }

    /// <summary>
    /// 3・2・1・GO! を順に出す。
    /// </summary>
    private IEnumerator CountRoutine()
    {
        for (int number = CountFrom; number >= 1; number--)
        {
            LumenSound.PlaySe(SeType.UiMove);
            yield return ShowStep(number.ToString(), NumberColor, StepSeconds, false);
        }

        // ここでゲームを動かす
        _counting = false;
        Time.timeScale = 1f;
        ResumePlayer();
        LumenSound.PlaySe(SeType.UiDecide);
        yield return ShowStep("GO!", GoColor, GoSeconds, true);

        Destroy(gameObject);
    }

    /// <summary>
    /// 1 つの文字を、ぽんと大きく出してから小さくする。ポーズ中は進めない。
    /// </summary>
    private IEnumerator ShowStep(string text, Color color, float seconds, bool fadeOut)
    {
        _label.text = text;
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (!IsPaused()) elapsed += Time.unscaledDeltaTime;
            float t = elapsed / seconds;

            // 出た瞬間は大きく、すぐ元の大きさへ
            float scale = Mathf.Lerp(1.6f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f));
            _label.rectTransform.localScale = Vector3.one * scale;

            Color c = color;
            c.a = fadeOut ? 1f - Mathf.Clamp01((t - 0.4f) / 0.6f) : 1f - Mathf.Clamp01((t - 0.8f) / 0.2f) * 0.6f;
            _label.color = c;
            yield return null;
        }
    }

    /// <summary>
    /// 画面のまんなかに大きな文字を作る。
    /// </summary>
    private void BuildLabel()
    {
        GameObject canvasObject = new GameObject("CountdownCanvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject labelObject = new GameObject("Count", typeof(RectTransform));
        RectTransform rect = (RectTransform)labelObject.transform;
        rect.SetParent(canvasObject.transform, false);
        rect.sizeDelta = new Vector2(800f, 400f);
        _label = labelObject.AddComponent<TextMeshProUGUI>();
        _label.fontSize = 240f;
        _label.alignment = TextAlignmentOptions.Center;
        _label.raycastTarget = false;
        _label.outlineWidth = 0.2f;
        _label.outlineColor = new Color32(0, 20, 40, 255);
    }

    /// <summary>
    /// 自機の移動・射撃・ライトを止める。
    /// </summary>
    private void StopPlayer()
    {
        foreach (PlayerMover mover in FindObjectsByType<PlayerMover>(FindObjectsSortMode.None)) Stop(mover);
        foreach (PlayerLightController light in FindObjectsByType<PlayerLightController>(FindObjectsSortMode.None)) Stop(light);
    }

    /// <summary>
    /// 動いている部品だけ止めて、あとで戻せるように覚えておく。
    /// </summary>
    private void Stop(Behaviour behaviour)
    {
        if (behaviour == null || !behaviour.enabled) return;
        behaviour.enabled = false;
        _stopped.Add(behaviour);
    }

    /// <summary>
    /// 止めた部品を元に戻す。
    /// </summary>
    private void ResumePlayer()
    {
        foreach (Behaviour behaviour in _stopped)
        {
            if (behaviour != null) behaviour.enabled = true;
        }
        _stopped.Clear();
    }

    /// <summary>
    /// ポーズ中かどうか。
    /// </summary>
    private bool IsPaused()
    {
        return _pause != null && _pause.IsPaused;
    }

    /// <summary>
    /// 途中でシーンを出たときも、止めた物と時間を戻す。
    /// </summary>
    private void OnDestroy()
    {
        ResumePlayer();
        if (_counting) Time.timeScale = 1f;
    }
}
