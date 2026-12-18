using UnityEngine;

// オンラインランキング（dreamlo）の設定
// Resources フォルダの「RankingConfig」を読む。コードが空なら、この PC の中だけのランキングになる
[CreateAssetMenu(fileName = "RankingConfig", menuName = "LUMEN/Ranking Config")]
public class RankingConfig : ScriptableObject
{
    [Tooltip("dreamlo のページで「Get Yours Now」を押すと出る private のコード（スコアを書きこむ用）")]
    [SerializeField] private string _privateCode = "";

    [Tooltip("同じページに出る public のコード（スコアを読む用）")]
    [SerializeField] private string _publicCode = "";

    [Tooltip("dreamlo の住所。ふつうは変えない")]
    [SerializeField] private string _baseUrl = "https://dreamlo.com/lb/";

    [Tooltip("ランキングに出す人数")]
    [SerializeField, Min(1)] private int _showCount = 10;

    [Tooltip("つながるまで待つ秒数。これを過ぎたら、この PC の記録を出す")]
    [SerializeField, Min(1)] private int _timeoutSeconds = 5;

    public string PrivateCode => _privateCode.Trim();
    public string PublicCode => _publicCode.Trim();
    public string BaseUrl => _baseUrl.Trim();
    public int ShowCount => _showCount;
    public int TimeoutSeconds => _timeoutSeconds;

    // コードが両方入っていればオンラインを使う
    public bool UseOnline => !string.IsNullOrEmpty(PrivateCode) && !string.IsNullOrEmpty(PublicCode);
}
