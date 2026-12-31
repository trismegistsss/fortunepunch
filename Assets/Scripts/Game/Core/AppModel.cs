namespace com.FortunePunch.Core
{
    public sealed class AppModel
    {
        public ReactiveProperty<bool> IsStartGame { get; } = new(false);
        public ReactiveProperty<bool> IsPauseGame { get; } = new(false);
        public ReactiveProperty<string> Scene { get; } = new(string.Empty);
        public ReactiveProperty<bool> IsNetworkAvailable { get; } = new(false);

        // false, если эта сцена уже текущая
        public bool GoScene(string name)
        {
            if (Scene.Value == name) return false;
            Scene.Value = name;
            return true;
        }
    }
}
