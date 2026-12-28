namespace WebAPI.Interface
{
    public interface ICacheService
    {
        /// <summary>
        /// Retorna o valor em cache ou, se não houver, busca no banco e guarda o resultado.
        /// </summary>
        Task<T> ObterOuCriarAsync<T>(string chave, Func<Task<T>> buscarNoBanco) where T : class;

        /// <summary>
        /// Remove as chaves do cache. Deve ser chamado sempre que o dado mudar no banco.
        /// </summary>
        Task RemoverAsync(params string[] chaves);
    }
}
