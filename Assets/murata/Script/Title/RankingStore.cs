using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// ランキングの保存と読みこみ
// ・この PC の中の記録（PlayerPrefs）にはいつも保存する
// ・RankingConfig にコードが入っていれば、オンライン（dreamlo）にも送る
public static class RankingStore
{
    // ランキングの 1 行
    public struct Entry
    {
        public string Name;
        public int Score;
    }

    private const string NameKey = "LUMEN.PlayerName";
    private const string LocalKey = "LUMEN.Ranking.Local";
    private const string PersonalBestKeyPrefix = "LUMEN.PersonalBest.";
    private const int LocalKeepCount = 20;
    private const int NameMaxLength = 10;
    public const string DefaultName = "NONAME";

    private static RankingConfig _config;
    private static bool _configLoaded;

    // 通信を動かすための見えない GameObject（シーンが変わっても消えない）
    private static RankingRunner _runner;

    public static RankingConfig Config
    {
        get
        {
            if (!_configLoaded)
            {
                _config = Resources.Load<RankingConfig>("RankingConfig");
                _configLoaded = true;
            }
            return _config;
        }
    }

    public static bool UseOnline => Config != null && Config.UseOnline;

    public static int ShowCount => Config != null ? Config.ShowCount : 10;

    // ランキングに載せる名前
    public static string PlayerName
    {
        get
        {
            string name = PlayerPrefs.GetString(NameKey, "");
            return string.IsNullOrEmpty(name) ? DefaultName : name;
        }
        set
        {
            PlayerPrefs.SetString(NameKey, CleanName(value));
            PlayerPrefs.Save();
        }
    }

    // 最後に記録したスコアで、その名前の自己ベストを更新したか
    public static bool LastIsPersonalBest { get; private set; }

    // 最後に記録する前の、その名前の自己ベスト（はじめてなら 0）
    public static int LastPreviousBest { get; private set; }

    // 名前がまだ決まっていないか
    public static bool HasPlayerName => !string.IsNullOrEmpty(PlayerPrefs.GetString(NameKey, ""));

    /// <summary>
    /// 名前から、送れない文字を取りのぞいて長さをそろえる。
    /// </summary>
    public static string CleanName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        StringBuilder builder = new StringBuilder();
        foreach (char c in name.Trim())
        {
            // URL や区切りに使われる文字は入れない
            if ("/\\|*?#%&+:<>\"'\t\r\n".IndexOf(c) >= 0) continue;
            builder.Append(c == ' ' ? '_' : c);
            if (builder.Length >= NameMaxLength) break;
        }
        return builder.ToString();
    }

    /// <summary>
    /// その名前の自己ベストを返す（記録がなければ 0）。
    /// </summary>
    public static int GetPersonalBest(string name)
    {
        return PlayerPrefs.GetInt(PersonalBestKeyPrefix + name, 0);
    }

    /// <summary>
    /// スコアを記録する。この PC に保存し、オンラインが使えるなら送る。
    /// </summary>
    public static void Submit(int score)
    {
        LastIsPersonalBest = false;
        LastPreviousBest = 0;
        if (score <= 0) return;

        string name = PlayerName;

        // 名前ごとの自己ベスト
        LastPreviousBest = GetPersonalBest(name);
        LastIsPersonalBest = score > LastPreviousBest;
        if (LastIsPersonalBest) PlayerPrefs.SetInt(PersonalBestKeyPrefix + name, score);

        List<Entry> local = LoadLocal();
        local.Add(new Entry { Name = name, Score = score });
        SaveLocal(local);

        if (UseOnline)
        {
            string url = $"{Config.BaseUrl}{Config.PrivateCode}/add/{UnityWebRequest.EscapeURL(name)}/{score}";
            GetRunner().StartCoroutine(Send(url, null));
        }
    }

    /// <summary>
    /// ランキングを読みこむ。終わったら（並べた記録, オンラインから読めたか）を返す。
    /// </summary>
    public static void Fetch(Action<List<Entry>, bool> onDone)
    {
        if (!UseOnline)
        {
            onDone?.Invoke(Top(LoadLocal(), ShowCount), false);
            return;
        }

        string url = $"{Config.BaseUrl}{Config.PublicCode}/pipe/{ShowCount}";
        GetRunner().StartCoroutine(Send(url, text =>
        {
            if (text == null)
            {
                // つながらなかったら、この PC の記録を出す
                onDone?.Invoke(Top(LoadLocal(), ShowCount), false);
                return;
            }
            onDone?.Invoke(ParsePipe(text), true);
        }));
    }

    /// <summary>
    /// URL に GET を送り、成功したら返ってきた文字、失敗したら null を渡す。
    /// </summary>
    private static IEnumerator Send(string url, Action<string> onDone)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = Config != null ? Config.TimeoutSeconds : 5;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"ランキングの通信に失敗しました: {request.error}");
                onDone?.Invoke(null);
                yield break;
            }
            onDone?.Invoke(request.downloadHandler.text);
        }
    }

    /// <summary>
    /// dreamlo の「名前|スコア|秒|メモ|日付|順番」の行を読む。
    /// </summary>
    private static List<Entry> ParsePipe(string text)
    {
        List<Entry> list = new List<Entry>();
        foreach (string line in text.Split('\n'))
        {
            string[] parts = line.Trim().Split('|');
            if (parts.Length < 2) continue;
            if (!int.TryParse(parts[1], out int score)) continue;
            list.Add(new Entry { Name = UnityWebRequest.UnEscapeURL(parts[0]).Replace('+', ' '), Score = score });
        }
        return Top(list, ShowCount);
    }

    /// <summary>
    /// スコアの高い順に並べて、上から count 件だけ返す。
    /// </summary>
    private static List<Entry> Top(List<Entry> list, int count)
    {
        List<Entry> sorted = new List<Entry>(list);
        sorted.Sort((a, b) => b.Score.CompareTo(a.Score));
        if (sorted.Count > count) sorted.RemoveRange(count, sorted.Count - count);
        return sorted;
    }

    /// <summary>
    /// この PC に保存した記録を読む。
    /// </summary>
    private static List<Entry> LoadLocal()
    {
        List<Entry> list = new List<Entry>();
        string saved = PlayerPrefs.GetString(LocalKey, "");
        foreach (string line in saved.Split('\n'))
        {
            int tab = line.LastIndexOf('\t');
            if (tab <= 0) continue;
            if (!int.TryParse(line.Substring(tab + 1), out int score)) continue;
            list.Add(new Entry { Name = line.Substring(0, tab), Score = score });
        }
        return list;
    }

    /// <summary>
    /// 記録を高い順に並べて、この PC に保存する。
    /// </summary>
    private static void SaveLocal(List<Entry> list)
    {
        StringBuilder builder = new StringBuilder();
        foreach (Entry entry in Top(list, LocalKeepCount))
        {
            builder.Append(entry.Name).Append('\t').Append(entry.Score).Append('\n');
        }
        PlayerPrefs.SetString(LocalKey, builder.ToString());
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 通信用の見えない GameObject を用意する。
    /// </summary>
    private static RankingRunner GetRunner()
    {
        if (_runner == null)
        {
            GameObject go = new GameObject("RankingRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<RankingRunner>();
        }
        return _runner;
    }
}

// RankingStore の通信（コルーチン）を動かすだけの部品
public class RankingRunner : MonoBehaviour
{
}
