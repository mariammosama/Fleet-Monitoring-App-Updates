using System.Collections.Concurrent;
using version1.Models;

namespace version1.Services
{
    public class DataPreloaderService
    {
        private readonly ConcurrentDictionary<string, Task<List<TruckIdle>>> _tasks = new();
        private Task<List<TruckIdle>>? _globalTask;
        private DateTime? _lastGlobalLoadTime;

        public void StartLoading(string username, TruckIdleRepository repository)
        {
            if (string.IsNullOrEmpty(username))
            {
                StartGlobalLoading(repository);
                return;
            }

            // Start a new task if one isn't already running for this user
            if (!_tasks.ContainsKey(username))
            {
                var task = Task.Run(async () => await repository.GetTruckIdleAsync());
                _tasks[username] = task;
                
                // Cleanup after 30 seconds to prevent memory leak
                _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ => {
                    _tasks.TryRemove(username, out Task<List<TruckIdle>>? _);
                });
            }
        }

        public void StartGlobalLoading(TruckIdleRepository repository)
        {
            if (_globalTask == null || _globalTask.IsFaulted || _globalTask.IsCanceled)
            {
                _globalTask = Task.Run(async () => await repository.GetTruckIdleAsync());
                _lastGlobalLoadTime = DateTime.Now;
            }
        }

        public async Task<List<TruckIdle>?> GetPreloadedDataAsync(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                if (_globalTask != null) return await _globalTask;
                return null;
            }

            if (_tasks.TryRemove(username, out var task))
            {
                return await task;
            }

            // Fallback to global if user-specific not found
            if (_globalTask != null) return await _globalTask;

            return null;
        }

        public (bool isReady, int count, string message) GetGlobalStatus()
        {
            if (_globalTask == null) return (false, 0, "Initializing...");
            if (!_globalTask.IsCompleted) return (false, 0, "Fetching fleet data...");
            
            try
            {
                var count = _globalTask.Result.Count;
                return (true, count, $"{count} Trucks Active");
            }
            catch
            {
                return (false, 0, "System status unavailable");
            }
        }
    }
}
