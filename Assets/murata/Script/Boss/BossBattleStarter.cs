using UnityEngine;

// 道中の最後で強制スクロールを止めて、ボス戦を始める
// ステージのシーンに 1 つだけ置く。スクロールの距離（ScrollController.Distance）が決めた距離に着いたら始まる
// 始まると GameEvents.RaiseBossStarted() を呼ぶので、ボスのタイムの計測（髙梨）と BGM の切り替え（BossSound）も自動で始まる
public class BossBattleStarter : MonoBehaviour
{
    // ボス戦を始めるスクロールの距離（StageGuide の Boss X と同じ値にする）
    // 試すときは小さくすると、すぐボス戦になる
    [SerializeField] private float _startDistance = 300f;

    // カメラに付いている強制スクロール。空なら Main Camera から探す
    [SerializeField] private ScrollController _scroll;

    // 出すボスの Prefab
    [SerializeField] private BossEntrance _bossPrefab;

    // ボスが止まる位置。画面の真ん中から右へどれだけずらすか
    [SerializeField] private float _bossStopOffsetX = 4.5f;

    // ボスを出す位置。画面の右端からさらに右へどれだけ離すか（ボスの体が画面に映らない距離にする）
    [SerializeField] private float _bossSpawnMargin = 5f;

    // もうボス戦が始まったか
    public bool IsStarted { get; private set; }

    // 出したボス。始まる前は null
    public BossEntrance Boss { get; private set; }

    /// <summary>
    /// 強制スクロールが設定されていなければ、Main Camera から探す。
    /// </summary>
    private void Start()
    {
        if (_scroll == null && Camera.main != null)
        {
            _scroll = Camera.main.GetComponent<ScrollController>();
        }

        if (_scroll == null)
        {
            Debug.LogError($"{name} の BossBattleStarter：ScrollController が見つかりません。Main Camera に付いているか確認してください", this);
        }

        if (_bossPrefab == null)
        {
            Debug.LogError($"{name} の BossBattleStarter：Boss Prefab を入れてください", this);
        }
    }

    /// <summary>
    /// スクロールの距離が決めた距離に着いたら、ボス戦を始める。
    /// </summary>
    private void Update()
    {
        if (IsStarted || _scroll == null) return;

        if (_scroll.Distance >= _startDistance)
        {
            StartBattle();
        }
    }

    /// <summary>
    /// ボス戦を始める。スクロールを止め、ボスを画面の右から出し、ボス戦が始まった合図を出す。
    /// 試すときは、再生中にこのコンポーネントの右上のメニューから呼べる。
    /// </summary>
    [ContextMenu("今すぐボス戦を始める")]
    public void StartBattle()
    {
        if (IsStarted) return;
        IsStarted = true;

        if (_scroll != null)
        {
            _scroll.StopScroll();
        }

        SpawnBoss();

        GameEvents.RaiseBossStarted();
    }

    /// <summary>
    /// ボスを画面の右の外に出し、止まる位置まで泳がせる。
    /// </summary>
    private void SpawnBoss()
    {
        Camera cam = Camera.main;
        if (_bossPrefab == null || cam == null) return;

        // スクロールが止まったあとの画面の真ん中と、右端までの距離
        Vector3 center = cam.transform.position;
        float halfWidth = cam.orthographicSize * cam.aspect;

        Vector3 spawnPosition = new Vector3(center.x + halfWidth + _bossSpawnMargin, center.y, 0f);
        Vector2 stopPosition = new Vector2(center.x + _bossStopOffsetX, center.y);

        Boss = Instantiate(_bossPrefab, spawnPosition, Quaternion.identity);
        Boss.Enter(stopPosition);
    }
}
