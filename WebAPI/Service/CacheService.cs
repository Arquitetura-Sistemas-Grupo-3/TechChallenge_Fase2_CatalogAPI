using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using WebAPI.Interface;

namespace WebAPI.Service
{
    /// <summary>
    /// Cache distribuído (Redis) no padrão cache-aside.
    /// Se o Redis falhar, a falha vai para o log e a requisição segue pelo banco.
    /// </summary>
    public class CacheService : ICacheService
    {
        private const int TtlPadraoEmSegundos = 300;

        private readonly IDistributedCache _cache;
        private readonly ILogger<CacheService> _logger;
        private readonly DistributedCacheEntryOptions _opcoes;

        public CacheService(IDistributedCache cache, IConfiguration configuration, ILogger<CacheService> logger)
        {
            _cache = cache;
            _logger = logger;

            var ttlEmSegundos = configuration.GetValue("Redis:TtlSeconds", TtlPadraoEmSegundos);
            _opcoes = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(ttlEmSegundos)
            };
        }

        public async Task<T> ObterOuCriarAsync<T>(string chave, Func<Task<T>> buscarNoBanco) where T : class
        {
            var valorEmCache = await LerAsync<T>(chave);
            if (valorEmCache is not null)
                return valorEmCache;

            var valor = await buscarNoBanco();
            await GravarAsync(chave, valor);

            return valor;
        }

        public async Task RemoverAsync(params string[] chaves)
        {
            foreach (var chave in chaves)
                await RemoverChaveAsync(chave);
        }

        private async Task<T?> LerAsync<T>(string chave) where T : class
        {
            try
            {
                var json = await _cache.GetStringAsync(chave);
                _logger.LogInformation("Cache {Resultado} {Chave}", json is null ? "MISS" : "HIT", chave);

                return json is null ? null : JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao ler {Chave} do Redis. Seguindo pelo banco", chave);
                return null;
            }
        }

        private async Task GravarAsync<T>(string chave, T valor)
        {
            try
            {
                await _cache.SetStringAsync(chave, JsonSerializer.Serialize(valor), _opcoes);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao gravar {Chave} no Redis", chave);
            }
        }

        private async Task RemoverChaveAsync(string chave)
        {
            try
            {
                await _cache.RemoveAsync(chave);
                _logger.LogInformation("Cache REMOVIDO {Chave}", chave);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao remover {Chave} do Redis. O valor antigo sai quando o TTL expirar", chave);
            }
        }
    }
}
