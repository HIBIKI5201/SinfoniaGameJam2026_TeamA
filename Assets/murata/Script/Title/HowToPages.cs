using System;
using UnityEngine;

// タイトルの「あそびかた」に出すページ
// Resources フォルダの「HowToPages」を TitleMenuExtras が読む。ページの文や絵は Inspector で変えられる
[CreateAssetMenu(fileName = "HowToPages", menuName = "LUMEN/How To Pages")]
public class HowToPages : ScriptableObject
{
    // 1 ページ分
    [Serializable]
    public class Page
    {
        [Tooltip("ページの見出し")]
        public string Title;

        [Tooltip("上にならべる絵（左から順に）。空でもよい")]
        public Sprite[] Images = new Sprite[0];

        [Tooltip("絵の下に出す名前（絵と同じ順）。空でもよい")]
        public string[] Captions = new string[0];

        [Tooltip("説明の文。<color=#FFF299>…</color> で色を変えられる")]
        [TextArea(4, 12)] public string Body;
    }

    [Tooltip("ページ。上から順に出す")]
    [SerializeField] private Page[] _pages = new Page[0];

    public Page[] Pages => _pages;
}
