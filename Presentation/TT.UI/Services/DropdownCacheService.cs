using Microsoft.Extensions.Caching.Memory;
using TT.Application.Managers;

namespace TT.UI.Services
{
    public interface IDropdownCacheService
    {
        Task<IEnumerable<T>> GetOrLoadAsync<T>(string cacheKey, Func<Task<IEnumerable<T>>> loader);
        void Invalidate(string cacheKey);
    }

    public class DropdownCacheService : IDropdownCacheService
    {
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan CacheExpiry = TimeSpan.FromMinutes(10);

        public DropdownCacheService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public async Task<IEnumerable<T>> GetOrLoadAsync<T>(string cacheKey, Func<Task<IEnumerable<T>>> loader)
        {
            if (_cache.TryGetValue(cacheKey, out IEnumerable<T>? cached) && cached != null)
                return cached;

            IEnumerable<T> data = await loader();
            _cache.Set(cacheKey, data, CacheExpiry);
            return data;
        }

        public void Invalidate(string cacheKey)
        {
            _cache.Remove(cacheKey);
        }
    }

    public static class DropdownCacheKeys
    {
        public static string Customers(int tenantId) => $"dropdown_customers_{tenantId}";
        public static string DeviceBrands(int tenantId) => $"dropdown_brands_{tenantId}";
        public static string DeviceModels(int tenantId) => $"dropdown_models_{tenantId}";
        public static string PartCategories(int tenantId) => $"dropdown_partcategories_{tenantId}";
        public static string AccessoryCategories(int tenantId) => $"dropdown_acccategories_{tenantId}";
        public static string Suppliers(int tenantId) => $"dropdown_suppliers_{tenantId}";
    }
}
