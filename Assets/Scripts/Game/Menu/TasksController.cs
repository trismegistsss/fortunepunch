using System;
using System.Linq;
using com.FortunePunch.Core;
using com.FortunePunch.Progress;
using com.FortunePunch.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Кнопка заданий на главной: замок до нужного уровня и красный значок, когда есть что забрать.
    [Serializable]
    public sealed class TaskButton
    {
        public Button button;
        public Image icon;
        public GameObject badge;
        public TMP_Text locked;
    }

    public sealed class TasksController : IInitializable, ITickable
    {
        private readonly TaskButton _day;
        private readonly TaskButton _week;
        private readonly Window<TasksView> _window;
        private readonly TaskService _tasks;
        private readonly Sprite _coinIcon;
        private readonly Sprite _gemIcon;
        private TaskPeriod _period;
        private float _refresh;

        public TasksController(TasksView prefab, TaskButton day, TaskButton week, TaskService tasks, Sprite coinIcon,
            Sprite gemIcon)
        {
            _day = day;
            _week = week;
            _tasks = tasks;
            _coinIcon = coinIcon;
            _gemIcon = gemIcon;
            _window = new Window<TasksView>(prefab, window =>
            {
                window.CloseClicked += () => _window.Close();
                window.TabClicked += week => Show(week ? TaskPeriod.Weekly : TaskPeriod.Daily);
                window.ClaimClicked += Claim;
                window.RerollClicked += Reroll;
                window.ClaimAllClicked += ClaimAll;
            });
        }

        public void Initialize()
        {
            _day.button.onClick.AddListener(() => Open(TaskPeriod.Daily));
            _week.button.onClick.AddListener(() => Open(TaskPeriod.Weekly));
            RefreshButtons();
        }

        public void Tick()
        {
            if (_window.IsOpen) ShowTimer();
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.5f;
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            Refresh(_day, TaskPeriod.Daily);
            Refresh(_week, TaskPeriod.Weekly);
        }

        private void Refresh(TaskButton button, TaskPeriod period)
        {
            var open = _tasks.Unlocked(period);
            button.icon.color = open ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            button.locked.text = open ? "" : $"с {_tasks.UnlockLevel(period)} ур.";
            button.badge.SetActive(_tasks.HasClaimable(period));
        }

        private void Open(TaskPeriod period)
        {
            if (!_tasks.Unlocked(period)) return;
            _window.Open();
            Show(period);
        }

        private void Show(TaskPeriod period)
        {
            if (!_tasks.Unlocked(period)) return;
            _period = period;
            _window.View.ShowTab(period == TaskPeriod.Weekly);
            Redraw();
        }

        private void Redraw()
        {
            var view = _window.View;
            if (view == null) return;

            var tasks = _tasks.Tasks(_period);
            view.ShowRows(tasks.Select(task =>
            {
                var row = _tasks.Row(task);
                return new TaskRowData
                {
                    Text = _tasks.Describe(task),
                    Icon = (int)_tasks.IconOf(task),
                    Progress = task.progress,
                    Need = row.needCount,
                    RewardIcon = Icon(row.rewardId),
                    Reward = row.rewardAmount,
                    Claimed = task.claimed
                };
            }).ToArray());
            view.ShowReroll(_tasks.Rerolls);

            var reward = _tasks.CompletionReward(_period);
            view.ShowCompletion($"За все задания\n{RewardService.Describe(reward.rewardId, reward.rewardAmount)}",
                tasks.Count(t => t.claimed), tasks.Count, _tasks.CanClaimReward(_period),
                _tasks.RewardClaimed(_period));
            ShowTimer();
            RefreshButtons();
        }

        private Sprite Icon(string itemId) => RewardService.Kind(itemId) == RewardKind.Gems ? _gemIcon : _coinIcon;

        private void ShowTimer()
        {
            var left = _tasks.UntilReset(_period);
            var time = left.TotalDays >= 1 ? $"{left.Days} д. {left.Hours:00}:{left.Minutes:00}"
                : $"{left.Hours:00}:{left.Minutes:00}:{left.Seconds:00}";
            _window.View.ShowTimer($"До обновления {time}");
        }

        private void Claim(int index)
        {
            var tasks = _tasks.Tasks(_period);
            if (index < tasks.Count && _tasks.Claim(_period, tasks[index])) Redraw();
        }

        private void Reroll(int index)
        {
            var tasks = _tasks.Tasks(_period);
            if (index < tasks.Count) _tasks.Reroll(tasks[index]);
            Redraw();
        }

        private void ClaimAll()
        {
            if (_tasks.ClaimReward(_period)) Redraw();
        }
    }
}
