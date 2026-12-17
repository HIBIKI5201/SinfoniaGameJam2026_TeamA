using TMPro;
using UnityEngine;

// 当たったところに、与えたダメージの数字を浮かべて消す（ボス戦などで使う）
// 文字は TextMeshPro なのでライトに関係なく光り、暗闇でも見える
// どこにも置かなくてよい。DamagePopup.Spawn(...) を呼ぶと、その場で数字を作る
public class DamagePopup : MonoBehaviour
{
    // 出てから消えるまでの秒数
    private const float LifeSeconds = 0.7f;

    // 消えるまでに上へ浮かぶ距離
    private const float RiseDistance = 0.9f;

    // 出た瞬間の大きさの倍率（ぽんと大きく出て、すぐもとの大きさに戻る）
    private const float PopScale = 1.6f;

    // ぽんと縮むまでの秒数
    private const float PopSeconds = 0.12f;

    // 薄くなり始める割合（0.5 なら半分の時間がたってから薄くなる）
    private const float FadeStartRatio = 0.5f;

    // 文字を描く Sorting Layer と順番（敵や光より手前）
    private const string SortingLayerName = "Effect";
    private const int SortingOrder = 30;

    private TextMeshPro _text;
    private Vector3 _startPosition;
    private Vector3 _baseScale;
    private Color _baseColor;
    private float _elapsed;

    /// <summary>
    /// 指定した場所にダメージの数字を出す。
    /// </summary>
    public static void Spawn(Vector3 position, int damage, Color color, float fontSize)
    {
        GameObject popupObject = new GameObject("DamagePopup");
        popupObject.transform.position = position;

        TextMeshPro text = popupObject.AddComponent<TextMeshPro>();
        text.text = damage.ToString();
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.rectTransform.sizeDelta = new Vector2(3f, 1.5f);
        text.sortingLayerID = SortingLayer.NameToID(SortingLayerName);
        text.sortingOrder = SortingOrder;

        DamagePopup popup = popupObject.AddComponent<DamagePopup>();
        popup._text = text;
        popup._startPosition = position;
        popup._baseScale = popupObject.transform.localScale;
        popup._baseColor = color;
    }

    /// <summary>
    /// 浮かべて、ぽんと縮めて、最後に薄くして消す。
    /// </summary>
    private void Update()
    {
        _elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(_elapsed / LifeSeconds);

        // 最初は速く、だんだんゆっくり上がる
        float eased = 1f - (1f - progress) * (1f - progress);
        transform.position = _startPosition + Vector3.up * (RiseDistance * eased);

        // 出た瞬間だけ大きく
        float pop = Mathf.Clamp01(_elapsed / PopSeconds);
        transform.localScale = _baseScale * Mathf.Lerp(PopScale, 1f, pop);

        // 後半で薄くする
        Color color = _baseColor;
        if (progress > FadeStartRatio)
        {
            color.a = _baseColor.a * (1f - (progress - FadeStartRatio) / (1f - FadeStartRatio));
        }
        _text.color = color;

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
