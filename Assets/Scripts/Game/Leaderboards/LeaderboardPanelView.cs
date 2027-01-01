using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Leaderboards
{
    // Заполняет готовые строки "Зала славы" (Main > RatingsPage): дети Rank, PlayerName, Score, Medal.
    // Пока не висит ни на одном объекте.
    public sealed class LeaderboardPanelView : MonoBehaviour
    {
        [SerializeField] private LeaderboardType type = LeaderboardType.Rating;
        [SerializeField] private RectTransform rowsRoot;          // Content списка
        [SerializeField] private RectTransform currentPlayerRow;  // CurrentPlayerRow

        private void OnEnable() => Refresh();

        public void Refresh() => Leaderboard.Load(type, result =>
        {
            if (this != null) Fill(result);
        });

        public void Show(LeaderboardType leaderboard)
        {
            type = leaderboard;
            Refresh();
        }

        private void Fill(LeaderboardResult result)
        {
            List<LeaderboardEntry> entries = result.rows;
            for (var i = 0; i < rowsRoot.childCount; i++)
            {
                var row = rowsRoot.GetChild(i);
                row.gameObject.SetActive(i < entries.Count);
                if (i < entries.Count) FillRow(row, entries[i]);
            }

            if (currentPlayerRow != null && result.player.rank > 0) FillRow(currentPlayerRow, result.player);
        }

        private static void FillRow(Transform row, LeaderboardEntry entry)
        {
            SetText(row, "Rank", entry.rank.ToString());
            SetText(row, "PlayerName", entry.name);
            SetText(row, "Score", entry.score.ToString("N0"));

            // медали есть только в первых трёх строках макета
            var medal = row.Find("Medal");
            if (medal != null) medal.gameObject.SetActive(entry.rank <= 3);

            var portrait = row.Find("PortraitMask/Portrait");
            if (portrait != null && entry.avatar != null && portrait.TryGetComponent(out Image image))
                image.sprite = Sprite.Create(entry.avatar, new Rect(0, 0, entry.avatar.width, entry.avatar.height), Vector2.one * 0.5f);
        }

        private static void SetText(Transform row, string child, string value)
        {
            var target = row.Find(child);
            if (target != null && target.TryGetComponent(out TMP_Text text)) text.text = value;
        }
    }
}
