# チーム開発ルール

運営のルール（[README.md](../README.md)・[AGENTS.md](../AGENTS.md)）に加えて、チームで守るルールです。
運営のルールと食い違うときは、運営のルールを優先します。

---

## 1. Git 運用

### ブランチ

- 作業ブランチの名前は `feature/英語名` にする（例：`feature/murata`）。
  - 1人で複数の作業を並行するときは `feature/英語名-作業名` にしてもよい（例：`feature/murata-title`）。
- `main` には直接 push しない。
- `main` は「いつでもビルドできる状態」に保つ。

### 作業の流れ

1. 作業を始める前に `main` をプルし、自分のブランチに取り込む。
2. 自分のブランチで作業し、こまめにコミットする。
3. push して、GitHub で Pull Request を作る。
   - 宛先が **チームのリポジトリの `main`** になっているか確認する。
   - 本文は PR テンプレートに沿って書き、「必須チェック」を埋める。
4. **マージボタンを押すのはリーダーだけ**。リーダーが内容を確認してマージする。
5. マージされたら、各自 `main` をプルし直す。

### コミット

- `.meta` ファイルは必ず一緒にコミットする。
- `Library/`・`Temp/`・`Logs/`・`UserSettings/`・`Build/` はコミットしない（`.gitignore` で除外済み）。
  変更一覧にこれらが大量に出てきたら手を止めて相談する。
- コミットメッセージの先頭には、できれば次のどれかを付ける。

| 接頭辞 | 使うとき | 例 |
| --- | --- | --- |
| `add` | ファイル・アセット・機能を新しく追加した | `add: プレイヤーの移動を追加` |
| `update` | 既存のものを変更・調整した | `update: ジャンプの高さを調整` |
| `fix` | バグを直した | `fix: 壁にめり込む不具合を修正` |
| `wip` | 作業の途中（`main` にはマージしない） | `wip: 敵AIの途中` |

---

## 2. Unity 運用

### シーンとプレハブ

- **同じシーン・同じプレハブを複数人で同時に編集しない**（きれいにマージできない）。
- 触る前に Discord で「今から〇〇を触ります」と宣言し、終わったら「終わりました」と伝える。
- 実装は **各自の作業用シーン** で行う（例：`Assets/Scenes/Work/Murata.unity`）。
- UI やギミックは **Prefab 化** して、本番シーンには Prefab を置くだけにする。
- 作業用シーンで作ったものを本番シーンへ組み込むのは **リーダー（または決めた担当者）** が行う。
  - タイミング：毎日の作業終わり（目安 20:00）に、マージ済みのものをまとめて組み込む。

### フォルダ

- 本番で使うスクリプトは `Assets/Scripts/` の下に、機能ごとのフォルダで置く（`Player/`・`Enemy/`・`UI/`・`System/` など）。
- 個人の試作は `Assets/英語名/` で行い、使えるようになったら本番のフォルダへ移す。
- 空のフォルダはコミットしない（Git は空フォルダを扱えず、`.meta` だけが残って他の人の環境でエラーの元になる）。

### アセットとパッケージ

- 使ってよいのは **Unity Asset Store の無料アセット** と **Unity Registry のパッケージ** だけ。
  - 期間限定クーポンなどで一時的に無料になっているアセットは使えない。
  - Git URL・OpenUPM・NuGet のライブラリは入れない。
- 入れる前に Discord で共有し、チームの了承を取る。
- Asset Store のアセットは `Assets/ThirdParty/` にインポートする。
- 画像・音・モデルなど、ゲームに入る素材を AI で作らない。

### 共通の設定

- Symphony Framework の設定（`Assets/Resources/SymphonyFramework/`）・Project Settings・Input Actions は **担当者1人だけ** が変更する。
  変えたいときは担当者に相談する。
- 共通クラスやインターフェースを変更するときは、事前にチームへ相談する。

---

## 3. タスク管理

- タスクは **GitHub Issues** で管理する（Projects のボードで「未着手 / 作業中 / 完了」を見えるようにする）。
- 作業を始めるとき、Issue を自分に割り当てて「作業中」にする。
- 作業が止まったら、止まっている理由を Issue にコメントする。
- 仕様を変えるときは、Discord でチーム全体に共有してから変える。
- 企画にない機能を独断で追加しない。追加したいときは先に相談する。
- 完了にするのは、**Issue に書いた完了条件を満たし、PR がマージされてから**。

---

## 4. コード規約

### 名前の付け方

| 対象 | 書き方 | 例 |
| --- | --- | --- |
| クラス・メソッド・プロパティ・enum | PascalCase | `PlayerMover`・`TakeDamage()`・`CurrentHp` |
| private フィールド | `_` ＋ camelCase | `_moveSpeed`・`_rigidbody` |
| ローカル変数・引数 | camelCase | `damage`・`targetPosition` |
| 定数 | PascalCase | `const int MaxHp = 100;` |
| bool | `is` / `can` / `has` で始める | `_isGrounded`・`CanJump`・`HasKey` |
| イベント | `On` ＋ 過去形 | `OnDied`・`OnScoreChanged` |

- 名前は英語にする。ローマ字（`teki`）や省略（`plr`）は使わない。
- **クラス名とファイル名を同じにする**（違うと Unity でアタッチできない）。

### フィールドと Inspector

- `public` フィールドは使わない。Inspector に出すものは `[SerializeField] private` にする。
- 外から値を読ませたいときは、読み取り専用のプロパティを用意する。
- マジックナンバー（意味の分からない数字の直書き）は使わない。
  調整したい数値は `[SerializeField]` に、変わらない数値は定数にする。

```csharp
[SerializeField] private float _moveSpeed = 5f;
private const int MaxHp = 100;
private int _hp;

public int Hp => _hp;   // 外からは読むだけ
```

### クラスの中の並び順

1. 定数
2. `[SerializeField]` のフィールド
3. private フィールド
4. プロパティ・イベント
5. Unity のメソッド（`Awake` → `OnEnable` → `Start` → `Update` → `OnDisable` → `OnDestroy`）
6. public メソッド
7. private メソッド

### Unity の書き方

- 入力は **Input System** だけを使う。`UnityEngine.Input` は使わない。
- `GetComponent` は `Awake` で1回だけ呼んでフィールドに入れておく。`Update` の中では呼ばない。
- `GameObject.Find`・`FindObjectOfType` は使わない。参照は `[SerializeField]` で渡すか、Symphony Framework の Partitura で取得する。
- シーン遷移・音・ポーズ・セーブは、Symphony Framework の機能を使う（自作しない）。

| やりたいこと | 使う機能 |
| --- | --- |
| マネージャーなどの共有 | Partitura |
| シーン遷移 | Attacca |
| BGM・SE・音量 | Sonority |
| ポーズ | Fermata |
| セーブ・ロード | Manuscript |

- シーン名・Tag・Layer は文字列で書かず、自動生成 enum か `[SceneNameSelector]`・`[TagSelector]` を使う。
- 1つのスクリプトは1つの役割にする（`PlayerMover`・`PlayerHealth` のように分ける）。目安は200行以内。

### コメント

- **クラスと public メソッドには XML ドキュメントコメント（`/// <summary>`）を必ず書く**。private メソッドは任意。
- 処理の中のコメントには「なぜそうしているか」を書く。
- 使わなくなったコードはコメントアウトで残さず、消す（Git に履歴が残っている）。

```csharp
/// <summary>プレイヤーの体力を管理する。</summary>
public class PlayerHealth : MonoBehaviour
{
    /// <summary>ダメージを受ける。体力が 0 以下になったら OnDied を呼ぶ。</summary>
    public void TakeDamage(int damage)
    {
        ...
    }
}
```

### ログ

- 確認用の `Debug.Log` は、PR を出す前に消す。
- 必須の参照が入っていないときは、`Awake` で `Debug.LogError` を出して気づけるようにする。
- Console にエラーや警告が出たままにしない。

---

## 5. PR を出す前のチェックリスト

- [ ] コンパイルエラーがない
- [ ] 関係するシーンで Play モードを1回以上通した
- [ ] `.meta` ファイルを一緒にコミットした
- [ ] 他の人が編集中のシーン・プレハブを触っていない
- [ ] 確認用の `Debug.Log` を消した
- [ ] PR の宛先がチームのリポジトリの `main` になっている
