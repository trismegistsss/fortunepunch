using System;
using System.Globalization;
using com.FortunePunch.Core;

namespace com.FortunePunch.Progress
{
    // Общее сохранение заданий, бонуса и уровня. Дни считаются по UTC.
    public sealed class ProgressStore : IInitializable
    {
        private const string SaveKey = "progress";

        private readonly ISaveStorage _storage;
        private readonly Func<DateTime> _utcNow;

        public ProgressStore(ISaveStorage storage, Func<DateTime> utcNow = null)
        {
            _storage = storage;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public ProgressData Data { get; private set; }
        public DateTime Now => _utcNow();

        public void Initialize() => Data = _storage.Load<ProgressData>(SaveKey) ?? new ProgressData();

        public void Save() => _storage.Save(SaveKey, Data);

        public static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
