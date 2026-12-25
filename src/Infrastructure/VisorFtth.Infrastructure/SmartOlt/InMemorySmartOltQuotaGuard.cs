using System.Collections.Concurrent;
using VisorFtth.Application.Common;

namespace VisorFtth.Infrastructure.SmartOlt;

public sealed class InMemorySmartOltQuotaGuard : ISmartOltQuotaGuard
{
    private readonly TimeSpan _syncCooldown = TimeSpan.FromSeconds(60);
    private readonly TimeSpan _signalCacheTtl = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _tenantLocks = new();
    private readonly ConcurrentDictionary<Guid, DateTime> _lastSyncUtc = new();
    private readonly ConcurrentDictionary<string, CachedSignalEntry> _signalCache = new();

    public async Task<QuotaLockResult> TryAcquireTenantSyncAsync(
        Guid tenantId,
        bool enforceCooldown,
        CancellationToken ct)
    {
        var gate = _tenantLocks.GetOrAdd(tenantId, _ => new SemaphoreSlim(1, 1));

        if (!enforceCooldown)
        {
            await gate.WaitAsync(ct);
            return new QuotaLockResult(true, 0, null, new SemaphoreLease(gate));
        }

        var entered = await gate.WaitAsync(0, ct);
        if (!entered)
        {
            return new QuotaLockResult(
                false,
                10,
                "Ya existe una sincronización en curso para este tenant.",
                null);
        }

        if (_lastSyncUtc.TryGetValue(tenantId, out var lastSync))
        {
            var elapsed = DateTime.UtcNow - lastSync;
            if (elapsed < _syncCooldown)
            {
                var remaining = Math.Max(1, (int)Math.Ceiling((_syncCooldown - elapsed).TotalSeconds));
                gate.Release();
                return new QuotaLockResult(
                    false,
                    remaining,
                    $"Espera {remaining}s antes de ejecutar otra sincronización manual.",
                    null);
            }
        }

        return new QuotaLockResult(true, 0, null, new SemaphoreLease(gate));
    }

    public void MarkTenantSyncCompleted(Guid tenantId)
    {
        _lastSyncUtc[tenantId] = DateTime.UtcNow;
    }

    public bool TryGetCachedOnuSignal(
        Guid tenantId,
        string onuExternalId,
        out SmartOltLiveSignalDto? cached)
    {
        var key = BuildSignalKey(tenantId, onuExternalId);
        if (_signalCache.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresUtc > DateTime.UtcNow)
            {
                cached = entry.Reading;
                return true;
            }

            _signalCache.TryRemove(key, out _);
        }

        cached = null;
        return false;
    }

    public void CacheOnuSignal(Guid tenantId, string onuExternalId, SmartOltLiveSignalDto reading)
    {
        var key = BuildSignalKey(tenantId, onuExternalId);
        _signalCache[key] = new CachedSignalEntry(reading, DateTime.UtcNow.Add(_signalCacheTtl));
    }

    private static string BuildSignalKey(Guid tenantId, string onuExternalId) =>
        $"{tenantId:N}:{onuExternalId.Trim().ToUpperInvariant()}";

    private sealed record CachedSignalEntry(SmartOltLiveSignalDto Reading, DateTime ExpiresUtc);

    private sealed class SemaphoreLease(SemaphoreSlim semaphore) : IAsyncDisposable
    {
        private int _released;

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                semaphore.Release();
            }

            return ValueTask.CompletedTask;
        }
    }
}
