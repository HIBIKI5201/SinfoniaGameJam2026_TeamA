using System;
using UnityEngine;

// BGM と効果音の「種類 → 音のファイル」の対応表。
// 作り方：Project ウィンドウで Assets/murata/Resources を右クリック →「Create」→「LUMEN」→「Sound Library」。
// 名前は SoundLibrary のままにする（LumenSound がこの名前で読み込む）。
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "LUMEN/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    // BGM 1 曲ぶんの設定
    [Serializable]
    public class BgmEntry
    {
        public BgmType Type;
        public AudioClip Clip;
        // この曲だけの音量（0〜1）。曲ごとの大きさのばらつきをそろえる
        [Range(0f, 1f)] public float Volume = 1f;
    }

    // 効果音 1 つぶんの設定
    [Serializable]
    public class SeEntry
    {
        public SeType Type;
        public AudioClip Clip;
        // この音だけの音量（0〜4）。1 より大きくすると元の音より大きくなる（ミキサーを最大にしても小さい音のため）
        [Range(0f, 4f)] public float Volume = 1f;
    }

    [SerializeField] private BgmEntry[] _bgms = Array.Empty<BgmEntry>();
    [SerializeField] private SeEntry[] _ses = Array.Empty<SeEntry>();

    /// <summary>
    /// type の BGM を探す。見つからなければ false。
    /// </summary>
    public bool TryGetBgm(BgmType type, out BgmEntry entry)
    {
        foreach (BgmEntry bgm in _bgms)
        {
            if (bgm != null && bgm.Type == type && bgm.Clip != null)
            {
                entry = bgm;
                return true;
            }
        }
        entry = null;
        return false;
    }

    /// <summary>
    /// type の効果音を探す。見つからなければ false。
    /// </summary>
    public bool TryGetSe(SeType type, out SeEntry entry)
    {
        foreach (SeEntry se in _ses)
        {
            if (se != null && se.Type == type && se.Clip != null)
            {
                entry = se;
                return true;
            }
        }
        entry = null;
        return false;
    }
}
