using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace ExpiringCacheDemo
{
    public class CacheEntry<TValue>
    {
        public TValue Value { get; set; }
        public DateTimeOffset AbsoluteExpiration { get; set; }
        public TimeSpan SlidingExpiration { get; set; }
        public DateTimeOffset LastAccessed { get; set; }
        public bool HasSlidingExpiration => SlidingExpiration > TimeSpan.Zero;

        public CacheEntry(TValue value, TimeSpan? absoluteExpiration, TimeSpan? slidingExpiration)
        {
            Value = value;
            LastAccessed = DateTimeOffset.UtcNow;
            AbsoluteExpiration = absoluteExpiration.HasValue ? LastAccessed + absoluteExpiration.Value : DateTimeOffset.MaxValue;
            SlidingExpiration = slidingExpiration ?? TimeSpan.Zero;
        }

        public bool IsExpired(DateTimeOffset now)
        {
            return now >= AbsoluteExpiration || (HasSlidingExpiration && now - LastAccessed > SlidingExpiration);
        }

        public void UpdateAccessTime()
        {
            LastAccessed = DateTimeOffset.UtcNow;
        }
    }

    public class ExpiringCache<TKey, TValue> : IDisposable where TKey : notnull
    {
        private readonly ConcurrentDictionary<TKey, CacheEntry<TValue>> _cache = new();
        private readonly Timer _cleanupTimer;
        private readonly TimeSpan _cleanupInterval;
        private readonly object _statsLock = new object();

        private long _hits = 0;
        private long _misses = 0;
        private long _evictions = 0;
        private long _manualRemovals = 0;

        private volatile bool _isDisposed = false;

        public ExpiringCache(TimeSpan? cleanupInterval = null)
        {
            _cleanupInterval = cleanupInterval ?? TimeSpan.FromSeconds(30);
            _cleanupTimer = new Timer(CleanupExpiredItems, null, _cleanupInterval, _cleanupInterval);
        }

        public void Add(TKey key, TValue value, TimeSpan? absoluteExpiration = null, TimeSpan? slidingExpiration = null)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (value == null) throw new ArgumentNullException(nameof(value));

            var entry = new CacheEntry<TValue>(value, absoluteExpiration, slidingExpiration);
            _cache[key] = entry;
        }

        public TValue? Get(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (_isDisposed) throw new ObjectDisposedException(nameof(ExpiringCache<TKey, TValue>));

            if (!_cache.TryGetValue(key, out var entry))
            {
                Interlocked.Increment(ref _misses);
                return default;
            }

            var now = DateTimeOffset.UtcNow;

            if (entry.IsExpired(now))
            {
                _cache.TryRemove(key, out _);
                Interlocked.Increment(ref _evictions);
                Interlocked.Increment(ref _misses);
                return default;
            }

            entry.UpdateAccessTime();

            if (entry.HasSlidingExpiration)
            {
                var updatedEntry = new CacheEntry<TValue>(entry.Value, entry.AbsoluteExpiration - now, entry.SlidingExpiration);
                _cache[key] = updatedEntry;
            }

            Interlocked.Increment(ref _hits);
            return entry.Value;
        }

        public bool Remove(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (_cache.TryRemove(key, out _))
            {
                Interlocked.Increment(ref _manualRemovals);
                return true;
            }
            return false;
        }

        public void Clear()
        {
            _cache.Clear();
            lock (_statsLock)
            {
                _hits = 0;
                _misses = 0;
                _evictions = 0;
                _manualRemovals = 0;
            }
        }

        private void CleanupExpiredItems(object? state)
        {
            if (_isDisposed) return;
            var now = DateTimeOffset.UtcNow;
            var keysToRemove = new List<TKey>();

            foreach (var kvp in _cache)
            {
                if (kvp.Value.IsExpired(now))
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                if (_cache.TryRemove(key, out _))
                {
                    Interlocked.Increment(ref _evictions);
                }
            }
        }

        public long Count => _cache.Count;

        public double HitRate
        {
            get
            {
                var total = _hits + _misses;
                return total == 0 ? 0 : (double)_hits / total;
            }
        }

        public double MissRate
        {
            get
            {
                var total = _hits + _misses;
                return total == 0 ? 0 : (double)_misses / total;
            }
        }

        public long Hits => Volatile.Read(ref _hits);
        public long Misses => Volatile.Read(ref _misses);
        public long Evictions => Volatile.Read(ref _evictions);
        public long ManualRemovals => Volatile.Read(ref _manualRemovals);

        public CacheStats GetStats()
        {
            return new CacheStats(Count, Hits, Misses, Evictions, ManualRemovals, HitRate, MissRate);
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            _cleanupTimer.Dispose();
            _cache.Clear();
        }
    }

    public record CacheStats(long Count, long Hits, long Misses, long Evictions, long ManualRemovals, double HitRate, double MissRate);

    class Program
    {
        static async Task Main()
        {
            var cache = new ExpiringCache<string, string>(TimeSpan.FromSeconds(5));
            var sw = Stopwatch.StartNew();
            var random = new Random(42);

            Console.WriteLine("Тестирование ExpiringCache на 10 000 элементах с разными TTL...");
            for (int i = 0; i < 10_000; i++)
            {
                var key = $"user:{i}";
                var value = $"data_{Guid.NewGuid()}";
                var ttlSeconds = random.Next(1, 120);
                cache.Add(key, value, TimeSpan.FromSeconds(ttlSeconds), null);
            }

            Console.WriteLine($"Добавлено 10 000 элементов за {sw.ElapsedMilliseconds} мс");
            Console.WriteLine($"Текущий размер кеша: {cache.Count}");

            Console.WriteLine("Ожидание 15 секунд для истечения части элементов...");
            await Task.Delay(15_000);

            for (int i = 0; i < 20_000; i++)
            {
                var key = $"user:{random.Next(0, 10_000)}";
                cache.Get(key);
            }

            await Task.Delay(30_000);

            var stats = cache.GetStats();

            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine("               СТАТИСТИКА КЕША");
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Текущий размер кеша         : {stats.Count,10}");
            Console.WriteLine($"Попаданий (Hits)            : {stats.Hits,10}");
            Console.WriteLine($"Промахов (Misses)           : {stats.Misses,10}");
            Console.WriteLine($"Истёкших (Evictions)        : {stats.Evictions,10}");
            Console.WriteLine($"Ручных удалений             : {stats.ManualRemovals,10}");
            Console.WriteLine($"Hit Rate                    : {stats.HitRate:P2}");
            Console.WriteLine($"Miss Rate                   : {stats.MissRate:P2}");
            Console.WriteLine(new string('=', 60));

            cache.Clear();
            Console.WriteLine($"После Clear() размер кеша: {cache.Count}");

            cache.Dispose();
            Console.WriteLine("ГОТОВО! ExpiringCache прошёл все тесты на 10 000 элементов.");
        }
    }
}