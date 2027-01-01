using System;
using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace com.FortunePunch.Core
{
    public sealed class CheckInternetService : IDisposable
    {
        private const string Url = "https://www.google.com/generate_204";

        private readonly AppModel _model;
        private readonly EventBus _bus;
        private CancellationTokenSource _cts;

        public CheckInternetService(AppModel model, EventBus bus)
        {
            _model = model;
            _bus = bus;
        }

        public void Start(float intervalSeconds = 3f)
        {
            Stop();
            _cts = new CancellationTokenSource();
            Run(intervalSeconds, _cts.Token);
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public void Dispose() => Stop();

        // разовая проверка (запуск игры)
        public static IEnumerator CheckOnce(Action<bool> done, int timeoutSeconds = 5)
        {
            using (var request = UnityWebRequest.Head(Url))
            {
                request.timeout = timeoutSeconds;
                yield return request.SendWebRequest();
                done(request.result == UnityWebRequest.Result.Success);
            }
        }

        private async void Run(float interval, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    using (var request = UnityWebRequest.Head(Url))
                    {
                        request.timeout = 5;
                        await request.SendWebRequest();
                        token.ThrowIfCancellationRequested();

                        var connected = request.result == UnityWebRequest.Result.Success;
                        _model.IsNetworkAvailable.Value = connected;
                        _bus.Fire(new InternetConnectionSignal { IsConnected = connected });
                    }

                    await Awaitable.WaitForSecondsAsync(interval, token);
                }
            }
            catch (OperationCanceledException) { }
        }
    }
}
