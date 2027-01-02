using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    public struct TaskRowData
    {
        public string Text;
        public int Icon;            // TaskMetric
        public int Progress, Need;
        public Sprite RewardIcon;
        public int Reward;
        public bool Claimed;
    }

    // Окно заданий по макету DailyTasksPopup: две вкладки, таймер, строки, замена и награда за все.
    public sealed class TasksView : GameWindow
    {
        [Serializable]
        public sealed class Row
        {
            public RectTransform root;
            public TMP_Text description;
            public Image icon;
            public Image rewardIcon;
            public TMP_Text reward;
            public Button claim;
            public TMP_Text claimLabel;
            public Scrollbar bar;
            public TMP_Text value;
        }

        [SerializeField] private TMP_Text title;
        [SerializeField] private Button close;
        [SerializeField] private Button dayTab;
        [SerializeField] private Button weekTab;
        [SerializeField] private TMP_Text timer;
        [SerializeField] private Row[] rows;
        [SerializeField] private Button reroll;
        [SerializeField] private TMP_Text rerollLabel;
        [SerializeField] private Image chest;
        [SerializeField] private TMP_Text completionTitle;
        [SerializeField] private Button claimAll;
        [SerializeField] private TMP_Text claimAllLabel;
        [SerializeField] private GameObject claimAllLock;
        [SerializeField] private Scrollbar completionBar;
        [SerializeField] private TMP_Text completionValue;

        [Header("Оформление")]
        [SerializeField] private Sprite tabActive;
        [SerializeField] private Sprite tabIdle;
        [SerializeField] private Sprite claimReady;
        [SerializeField] private Sprite claimIdle;
        [SerializeField] private Sprite dayChest;
        [SerializeField] private Sprite weekChest;
        [SerializeField] private Sprite[] icons;        // по TaskMetric

        public event Action CloseClicked;
        public event Action<bool> TabClicked;           // true - неделя
        public event Action<int> ClaimClicked;
        public event Action<int> RerollClicked;
        public event Action ClaimAllClicked;

        private bool _choosing;                         // ждём, какое задание заменить

        protected override void Awake()
        {
            base.Awake();
            close.onClick.AddListener(() => CloseClicked?.Invoke());
            dayTab.onClick.AddListener(() => TabClicked?.Invoke(false));
            weekTab.onClick.AddListener(() => TabClicked?.Invoke(true));
            claimAll.onClick.AddListener(() => ClaimAllClicked?.Invoke());
            reroll.onClick.AddListener(() => Choosing = !_choosing);
            for (var i = 0; i < rows.Length; i++)
            {
                var index = i;
                rows[i].claim.onClick.AddListener(() =>
                {
                    if (!_choosing) ClaimClicked?.Invoke(index);
                    else
                    {
                        Choosing = false;
                        RerollClicked?.Invoke(index);
                    }
                });
            }
        }

        private TaskRowData[] _data = Array.Empty<TaskRowData>();

        private bool Choosing
        {
            get => _choosing;
            set
            {
                _choosing = value;
                ShowRows(_data);
            }
        }

        public void ShowTab(bool week)
        {
            _choosing = false;
            title.text = week ? "ЗАДАНИЯ НЕДЕЛИ" : "ЗАДАНИЯ ДНЯ";
            dayTab.image.sprite = week ? tabIdle : tabActive;
            weekTab.image.sprite = week ? tabActive : tabIdle;
            chest.sprite = week ? weekChest : dayChest;
            reroll.gameObject.SetActive(!week);
        }

        public void ShowTimer(string text) => timer.text = text;

        public void ShowRows(TaskRowData[] data)
        {
            _data = data;
            for (var i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.root.gameObject.SetActive(i < data.Length);
                if (i >= data.Length) continue;

                var task = data[i];
                var done = task.Progress >= task.Need;
                row.description.text = task.Text;
                row.icon.sprite = icons[Mathf.Clamp(task.Icon, 0, icons.Length - 1)];
                row.icon.preserveAspect = true;
                row.rewardIcon.sprite = task.RewardIcon;
                row.rewardIcon.preserveAspect = true;
                row.reward.text = task.Reward.ToString();
                SetBar(row.bar, (float)task.Progress / task.Need);
                row.value.text = $"{task.Progress}/{task.Need}";

                var replace = _choosing && !done && !task.Claimed;
                var ready = replace || done && !task.Claimed;
                row.claim.interactable = ready;
                row.claim.image.sprite = ready ? claimReady : claimIdle;
                row.claimLabel.text = replace ? "ЗАМЕНИТЬ" : task.Claimed ? "ПОЛУЧЕНО" : done ? "ЗАБРАТЬ" : "В ПРОЦЕССЕ";
            }
        }

        public void ShowReroll(int left)
        {
            rerollLabel.text = _choosing ? "ВЫБЕРИТЕ ЗАДАНИЕ" : $"ЗАМЕНИТЬ ЗАДАНИЕ\nОсталось: {left}/3";
            reroll.interactable = left > 0;
        }

        public void ShowCompletion(string reward, int claimed, int total, bool ready, bool taken)
        {
            completionTitle.text = reward;
            SetBar(completionBar, total > 0 ? (float)claimed / total : 0f);
            completionValue.text = $"{claimed}/{total}";
            claimAll.interactable = ready;
            claimAll.image.sprite = ready ? claimReady : claimIdle;
            claimAllLabel.text = taken ? "ПОЛУЧЕНО" : "ЗАБРАТЬ";
            claimAllLock.SetActive(!ready && !taken);
        }

        private static void SetBar(Scrollbar bar, float fraction)
        {
            bar.value = 0f;
            bar.size = Mathf.Clamp01(fraction);
            bar.handleRect.gameObject.SetActive(fraction > 0f);
        }
    }
}
