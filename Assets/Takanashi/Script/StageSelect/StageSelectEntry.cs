using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ステージ選択画面で、1つのステージに対応するボタンと遷移先をまとめたもの。
/// StageSelectControllerのInspectorで、ステージの数だけ登録する。
/// </summary>
[Serializable]
public class StageSelectEntry
{
    [SerializeField] private string _sceneName;
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _highScoreText;

    /// <summary>このボタンを押したときに読み込むステージのシーン名。</summary>
    public string SceneName => _sceneName;

    /// <summary>このステージを選ぶボタン。</summary>
    public Button Button => _button;

    /// <summary>ハイスコアを表示するTextMeshPro。表示しない場合は空欄でよい。</summary>
    public TMP_Text HighScoreText => _highScoreText;
}
