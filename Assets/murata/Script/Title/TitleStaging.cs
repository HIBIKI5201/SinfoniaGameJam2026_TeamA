using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// タイトル画面の演出
// 真っ暗な深海で、左下の潜水艇のライト（水色の扇）がゆっくり上下に首を振る
// ライトが「LUMEN」のロゴに当たると、ロゴが光って浮かび上がり、そのあとボタンが出てくる（何か押したらすぐ出る）
// まわりには白い粒（マリンスノー）と泡が漂い、ときどき魚が横切る。粒と魚はライトに照らされたときだけ見える
// 選んでいるボタンの文字は水色に光って、少し大きくなる
// 背景・潜水艇・ライトは TitleScenery（シーンに置くと再生前から見える）を使う。粒と泡の絵はプログラムで描いた丸（素材は使わない）
// タイトルシーンの空の GameObject に付ける
public class TitleStaging : MonoBehaviour
{
    // 横切る魚 1 種類ぶんの設定
    [System.Serializable]
    public class FishKind
    {
        [Tooltip("パラパラアニメのコマ（右向きの絵）")]
        public Sprite[] Frames;

        [Tooltip("大きさ")]
        public float Scale = 1f;

        [Tooltip("泳ぐ速さ（1 秒に何マス）")]
        public float Speed = 1.5f;

        [Tooltip("1 秒に何コマ進めるか")]
        public float FramesPerSecond = 8f;

        [Tooltip("出やすさ（大きいほどよく出る）")]
        public float Weight = 1f;
    }

    [Header("つなぐもの")]
    [Tooltip("背景・潜水艇・ライトのまとまり（TitleScenery）。シーンに置いた物を入れると、再生前からエディタで見える。Prefab そのものを入れたときは、再生したときに作る")]
    [SerializeField] private GameObject _sceneryPrefab;

    [Tooltip("ライトで照らされたときだけ見える材質（Sprite-Lit-Default）。粒・泡・魚に使う")]
    [SerializeField] private Material _litMaterial;

    [Tooltip("「LUMEN」のロゴの文字")]
    [SerializeField] private TMP_Text _logo;

    [Tooltip("ボタンをまとめた親。ロゴが光ったあとに出てくる")]
    [SerializeField] private RectTransform _buttonsRoot;

    [Tooltip("選んでいるときに光らせるボタン")]
    [SerializeField] private Button[] _buttons;

    [Header("ライトの首振り")]
    [Tooltip("ライトが一番下を向いたときの角度（右向きを 0、上向きをプラス）")]
    [SerializeField] private float _sweepMinAngle = -15f;

    [Tooltip("ライトが一番上を向いたときの角度")]
    [SerializeField] private float _sweepMaxAngle = 40f;

    [Tooltip("ライトが 1 往復する秒数")]
    [SerializeField, Min(0.5f)] private float _sweepPeriod = 8f;

    [Tooltip("潜水艇がゆらゆらする幅（横, 縦）")]
    [SerializeField] private Vector2 _bobRange = new Vector2(0.25f, 0.15f);

    [Header("ロゴ")]
    [Tooltip("ロゴの明るさがこれを超えたら、光って浮かび上がる")]
    [SerializeField, Range(0.05f, 1f)] private float _revealThreshold = 0.35f;

    [Tooltip("ライトが当たらなくても、この秒数たったらロゴを出す")]
    [SerializeField, Min(0f)] private float _maxRevealSeconds = 4f;

    [Tooltip("浮かび上がったあとのロゴの色（白とこの色の間でゆっくり光る）")]
    [SerializeField] private Color _logoGlowColor = new Color(0.45f, 1f, 1f, 1f);

    [Tooltip("ボタンが出てくるまでの秒数")]
    [SerializeField, Min(0.05f)] private float _buttonsFadeSeconds = 0.8f;

    [Tooltip("選んでいるボタンの文字の色")]
    [SerializeField] private Color _selectedColor = new Color(0.45f, 1f, 1f, 1f);

    [Tooltip("選んでいるボタンの文字の大きさ（倍）")]
    [SerializeField] private float _selectedScale = 1.15f;

    [Header("マリンスノー・泡")]
    [Tooltip("漂う白い粒の数")]
    [SerializeField, Min(0)] private int _snowCount = 80;

    [Tooltip("泡が出る間隔（秒）")]
    [SerializeField, Min(0.05f)] private float _bubbleInterval = 0.35f;

    [Header("横切る魚")]
    [Tooltip("横切る魚の種類")]
    [SerializeField] private FishKind[] _fishKinds;

    [Tooltip("次の魚が出るまでの秒数（この範囲でランダム）")]
    [SerializeField] private Vector2 _fishInterval = new Vector2(1.5f, 3.5f);

    [Tooltip("並べる順番（ソーティングレイヤー）の名前")]
    [SerializeField] private string _sortingLayerName = "Enemy";

    // 動いている粒・泡・魚
    private class Mote
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Velocity;
        public float Phase;
        public float Age;
        public float Life;
        public FishKind Kind;
    }

    private readonly List<Mote> _snow = new List<Mote>();
    private readonly List<Mote> _bubbles = new List<Mote>();
    private readonly List<Mote> _fish = new List<Mote>();

    private Transform _submarine;
    private Vector3 _submarineHome;
    private Light2D _beam;
    private Camera _camera;
    private Sprite _dotSprite;
    private CanvasGroup _buttonsGroup;
    private Vector3 _logoScale;
    private Color _logoColor;
    private Vector3[] _buttonScales;
    private Color[] _buttonColors;
    private TMP_Text[] _buttonLabels;

    private bool _revealed;
    private float _revealTime;
    private float _nextBubbleTime;
    private float _nextFishTime;

    /// <summary>
    /// 背景を真っ暗にして、潜水艇・ライト・粒を作る。ロゴとボタンは隠しておく。
    /// </summary>
    private void Awake()
    {
        _camera = Camera.main;
        if (_camera != null)
        {
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
        }

        _dotSprite = CreateDotSprite(16);

        if (_sceneryPrefab != null)
        {
            // シーンに置いてある物ならそのまま使い、Prefab そのものなら作る
            GameObject scenery = _sceneryPrefab.scene.IsValid() ? _sceneryPrefab : Instantiate(_sceneryPrefab);
            _submarine = scenery.transform.Find("Submarine");
            if (_submarine != null)
            {
                _submarineHome = _submarine.position;
                Transform beam = _submarine.Find("Beam");
                if (beam != null) _beam = beam.GetComponent<Light2D>();
            }
        }

        if (_logo != null)
        {
            _logoScale = _logo.rectTransform.localScale;
            _logoColor = _logo.color;
            SetLogoAlpha(0f);
        }

        if (_buttonsRoot != null)
        {
            _buttonsGroup = _buttonsRoot.GetComponent<CanvasGroup>();
            if (_buttonsGroup == null) _buttonsGroup = _buttonsRoot.gameObject.AddComponent<CanvasGroup>();
            _buttonsGroup.alpha = 0f;
        }

        int count = _buttons != null ? _buttons.Length : 0;
        _buttonLabels = new TMP_Text[count];
        _buttonScales = new Vector3[count];
        _buttonColors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            if (_buttons[i] == null) continue;
            _buttonLabels[i] = _buttons[i].GetComponentInChildren<TMP_Text>(true);
            _buttonScales[i] = _buttons[i].transform.localScale;
            if (_buttonLabels[i] != null) _buttonColors[i] = _buttonLabels[i].color;
        }

        for (int i = 0; i < _snowCount; i++)
        {
            _snow.Add(CreateSnow(true));
        }

        _nextFishTime = Time.time + 0.5f;
    }

    /// <summary>
    /// ライトの首振り・ロゴ・ボタン・粒・泡・魚を毎フレーム動かす。
    /// </summary>
    private void Update()
    {
        float dt = Time.deltaTime;

        MoveSubmarine();
        UpdateLogo();
        UpdateButtons(dt);
        UpdateSnow(dt);
        UpdateBubbles(dt);
        UpdateFish(dt);
    }

    /// <summary>
    /// 潜水艇をゆらゆらさせ、ライトをゆっくり上下に振る。
    /// </summary>
    private void MoveSubmarine()
    {
        float time = Time.time;
        if (_submarine != null)
        {
            Vector3 offset = new Vector3(Mathf.Sin(time * 0.4f) * _bobRange.x, Mathf.Sin(time * 0.9f) * _bobRange.y, 0f);
            _submarine.position = _submarineHome + offset;
            _submarine.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.9f + 0.6f) * 3f);
        }

        if (_beam != null)
        {
            float wave = (Mathf.Sin(time * Mathf.PI * 2f / _sweepPeriod - Mathf.PI * 0.5f) + 1f) * 0.5f;
            float angle = Mathf.Lerp(_sweepMinAngle, _sweepMaxAngle, wave);
            // Light2D の扇は transform.up の向きに広がるので、右向き（0 度）は -90 度回す
            _beam.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }
    }

    /// <summary>
    /// ライトが当たった明るさでロゴを見せ、しっかり当たったら光らせて残す。
    /// </summary>
    private void UpdateLogo()
    {
        if (_logo == null) return;

        if (!_revealed)
        {
            float amount = LightAt(ScreenToWorld(_logo.rectTransform.position));
            SetLogoAlpha(Mathf.Clamp01(amount / _revealThreshold) * 0.6f);
            if (amount >= _revealThreshold || Time.timeSinceLevelLoad >= _maxRevealSeconds || AnyInputPressed())
            {
                Reveal();
            }
            return;
        }

        // 浮かび上がった直後はぽんと大きくなって白く光り、そのあとは白と水色の間でゆっくり光る
        float since = Time.time - _revealTime;
        float punch = Mathf.Exp(-since * 5f) * 0.25f;
        _logo.rectTransform.localScale = _logoScale * (1f + punch);
        float glow = (Mathf.Sin(since * 1.6f) + 1f) * 0.5f;
        Color color = Color.Lerp(_logoColor, _logoGlowColor, glow * 0.6f);
        color = Color.Lerp(color, Color.white, Mathf.Exp(-since * 3f));
        color.a = 1f;
        _logo.color = color;
    }

    /// <summary>
    /// ロゴを浮かび上がらせて、ボタンを出し始める。
    /// </summary>
    private void Reveal()
    {
        _revealed = true;
        _revealTime = Time.time;
        LumenSound.PlaySe(SeType.UiDecide);
    }

    /// <summary>
    /// ボタンをふわっと出し、選んでいるボタンの文字を光らせる。
    /// </summary>
    private void UpdateButtons(float dt)
    {
        if (_buttonsGroup != null)
        {
            float target = _revealed ? 1f : 0f;
            _buttonsGroup.alpha = Mathf.MoveTowards(_buttonsGroup.alpha, target, dt / _buttonsFadeSeconds);
        }

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < _buttonLabels.Length; i++)
        {
            if (_buttons[i] == null) continue;
            bool isSelected = selected == _buttons[i].gameObject;
            Vector3 targetScale = _buttonScales[i] * (isSelected ? _selectedScale : 1f);
            _buttons[i].transform.localScale = Vector3.Lerp(_buttons[i].transform.localScale, targetScale, 1f - Mathf.Exp(-dt * 14f));
            if (_buttonLabels[i] != null)
            {
                Color target = isSelected ? _selectedColor : _buttonColors[i];
                if (isSelected) target = Color.Lerp(target, Color.white, (Mathf.Sin(Time.time * 6f) + 1f) * 0.15f);
                _buttonLabels[i].color = target;
            }
        }
    }

    /// <summary>
    /// 白い粒をゆっくり沈ませ、画面の外に出たら反対側へ戻す。
    /// </summary>
    private void UpdateSnow(float dt)
    {
        GetScreenHalf(out float halfWidth, out float halfHeight);
        Vector2 center = _camera != null ? (Vector2)_camera.transform.position : Vector2.zero;
        foreach (Mote mote in _snow)
        {
            mote.Phase += dt;
            Vector3 position = mote.Transform.position;
            position.x += (mote.Velocity.x + Mathf.Sin(mote.Phase * 0.8f) * 0.08f) * dt;
            position.y += mote.Velocity.y * dt;
            if (position.y < center.y - halfHeight - 0.3f) position.y = center.y + halfHeight + 0.3f;
            if (position.x < center.x - halfWidth - 0.3f) position.x = center.x + halfWidth + 0.3f;
            if (position.x > center.x + halfWidth + 0.3f) position.x = center.x - halfWidth - 0.3f;
            mote.Transform.position = position;
        }
    }

    /// <summary>
    /// 潜水艇から泡を出し、ゆらゆら上らせて消す。
    /// </summary>
    private void UpdateBubbles(float dt)
    {
        if (_submarine != null && Time.time >= _nextBubbleTime)
        {
            _nextBubbleTime = Time.time + _bubbleInterval * Random.Range(0.6f, 1.4f);
            Mote bubble = CreateMote("Bubble", _dotSprite, Random.Range(0.06f, 0.14f), new Color(0.8f, 0.95f, 1f, 0.7f));
            bubble.Transform.position = _submarine.position + new Vector3(Random.Range(-0.6f, -0.2f), Random.Range(0.1f, 0.3f), 0f);
            bubble.Velocity = new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.5f, 0.9f));
            bubble.Life = Random.Range(2.5f, 4f);
            bubble.Phase = Random.Range(0f, 6f);
            _bubbles.Add(bubble);
        }

        for (int i = _bubbles.Count - 1; i >= 0; i--)
        {
            Mote bubble = _bubbles[i];
            bubble.Age += dt;
            if (bubble.Age >= bubble.Life)
            {
                Destroy(bubble.Transform.gameObject);
                _bubbles.RemoveAt(i);
                continue;
            }
            Vector3 position = bubble.Transform.position;
            position.x += (bubble.Velocity.x + Mathf.Sin(bubble.Age * 5f + bubble.Phase) * 0.25f) * dt;
            position.y += bubble.Velocity.y * dt;
            bubble.Transform.position = position;
            Color color = bubble.Renderer.color;
            color.a = 0.7f * (1f - bubble.Age / bubble.Life);
            bubble.Renderer.color = color;
        }
    }

    /// <summary>
    /// ときどき魚を画面の端から出して横切らせる。反対側の外に出たら消す。
    /// </summary>
    private void UpdateFish(float dt)
    {
        GetScreenHalf(out float halfWidth, out float halfHeight);
        Vector2 center = _camera != null ? (Vector2)_camera.transform.position : Vector2.zero;

        if (Time.time >= _nextFishTime && _fishKinds != null && _fishKinds.Length > 0)
        {
            _nextFishTime = Time.time + Random.Range(_fishInterval.x, _fishInterval.y);
            FishKind kind = PickFish();
            if (kind != null && kind.Frames != null && kind.Frames.Length > 0)
            {
                bool toLeft = Random.value < 0.6f;
                Mote fish = CreateMote("Fish", kind.Frames[0], kind.Scale, Color.white);
                fish.Kind = kind;
                fish.Renderer.flipX = toLeft;
                float x = toLeft ? center.x + halfWidth + 1.5f : center.x - halfWidth - 1.5f;
                float y = center.y + Random.Range(-halfHeight * 0.75f, halfHeight * 0.85f);
                fish.Transform.position = new Vector3(x, y, 0f);
                fish.Velocity = new Vector2((toLeft ? -1f : 1f) * kind.Speed * Random.Range(0.8f, 1.2f), 0f);
                fish.Phase = Random.Range(0f, 6f);
                _fish.Add(fish);
            }
        }

        for (int i = _fish.Count - 1; i >= 0; i--)
        {
            Mote fish = _fish[i];
            fish.Age += dt;
            Vector3 position = fish.Transform.position;
            position.x += fish.Velocity.x * dt;
            position.y += Mathf.Sin(fish.Age * 1.8f + fish.Phase) * 0.25f * dt;
            fish.Transform.position = position;

            Sprite[] frames = fish.Kind.Frames;
            int frame = Mathf.FloorToInt(fish.Age * fish.Kind.FramesPerSecond) % frames.Length;
            fish.Renderer.sprite = frames[frame];

            if (Mathf.Abs(position.x - center.x) > halfWidth + 3f)
            {
                Destroy(fish.Transform.gameObject);
                _fish.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 出やすさに合わせて、魚の種類を 1 つ選ぶ。
    /// </summary>
    private FishKind PickFish()
    {
        float total = 0f;
        foreach (FishKind kind in _fishKinds) total += Mathf.Max(0f, kind.Weight);
        float pick = Random.value * total;
        foreach (FishKind kind in _fishKinds)
        {
            pick -= Mathf.Max(0f, kind.Weight);
            if (pick <= 0f) return kind;
        }
        return _fishKinds[_fishKinds.Length - 1];
    }

    /// <summary>
    /// 白い粒を 1 つ作る。最初は画面のどこかに散らばらせる。
    /// </summary>
    private Mote CreateSnow(bool scatter)
    {
        Mote mote = CreateMote("Snow", _dotSprite, Random.Range(0.03f, 0.1f), new Color(0.85f, 0.95f, 1f, Random.Range(0.5f, 1f)));
        GetScreenHalf(out float halfWidth, out float halfHeight);
        Vector2 center = _camera != null ? (Vector2)_camera.transform.position : Vector2.zero;
        mote.Transform.position = new Vector3(
            center.x + Random.Range(-halfWidth, halfWidth),
            center.y + (scatter ? Random.Range(-halfHeight, halfHeight) : halfHeight + 0.3f),
            0f);
        mote.Velocity = new Vector2(Random.Range(-0.08f, 0.03f), -Random.Range(0.08f, 0.25f));
        mote.Phase = Random.Range(0f, 10f);
        return mote;
    }

    /// <summary>
    /// ライトで照らされたときだけ見える絵を 1 つ作る。
    /// </summary>
    private Mote CreateMote(string name, Sprite sprite, float scale, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        if (_litMaterial != null) renderer.sharedMaterial = _litMaterial;
        renderer.sortingLayerName = _sortingLayerName;
        return new Mote { Transform = go.transform, Renderer = renderer };
    }

    /// <summary>
    /// ライトが、その場所をどれだけ明るくしているか（0〜）。中心から離れるほど・扇のふちに行くほど暗くなる。
    /// </summary>
    private float LightAt(Vector2 position)
    {
        if (_beam == null || !_beam.enabled) return 0f;

        Vector2 toTarget = position - (Vector2)_beam.transform.position;
        float distance = toTarget.magnitude;
        float outer = _beam.pointLightOuterRadius;
        float inner = Mathf.Min(_beam.pointLightInnerRadius, outer);
        float radial = outer > inner ? Mathf.InverseLerp(outer, inner, distance) : (distance <= outer ? 1f : 0f);

        float angular = 1f;
        float outerAngle = _beam.pointLightOuterAngle;
        if (outerAngle < 360f && distance > 0.001f)
        {
            float innerAngle = Mathf.Min(_beam.pointLightInnerAngle, outerAngle);
            float angle = Vector2.Angle(_beam.transform.up, toTarget);
            angular = outerAngle > innerAngle
                ? Mathf.InverseLerp(outerAngle * 0.5f, innerAngle * 0.5f, angle)
                : (angle <= outerAngle * 0.5f ? 1f : 0f);
        }
        return radial * angular;
    }

    /// <summary>
    /// 何かボタン・キー・クリックが押されたか（ロゴを待たずに出すため）。
    /// </summary>
    private static bool AnyInputPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Gamepad.current != null)
        {
            Gamepad pad = Gamepad.current;
            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) return true;
        }
        return false;
    }

    /// <summary>
    /// 画面（Overlay のキャンバス）の位置を、ワールドの位置にする。
    /// </summary>
    private Vector2 ScreenToWorld(Vector3 screenPosition)
    {
        if (_camera == null) return Vector2.zero;
        screenPosition.z = -_camera.transform.position.z;
        return _camera.ScreenToWorldPoint(screenPosition);
    }

    /// <summary>
    /// カメラの映す範囲の半分の幅と高さ。
    /// </summary>
    private void GetScreenHalf(out float halfWidth, out float halfHeight)
    {
        halfHeight = _camera != null ? _camera.orthographicSize : 5f;
        halfWidth = halfHeight * (_camera != null ? _camera.aspect : 16f / 9f);
    }

    /// <summary>
    /// ロゴの透明さだけ変える。
    /// </summary>
    private void SetLogoAlpha(float alpha)
    {
        Color color = _logoColor;
        color.a = alpha;
        _logo.color = color;
    }

    /// <summary>
    /// ふちがぼけた白い丸の絵を作る（1 マスの大きさ）。
    /// </summary>
    private static Sprite CreateDotSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
