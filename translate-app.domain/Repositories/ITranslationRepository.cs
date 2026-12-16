using translate_app.Domain.Entities;

namespace translate_app.Domain.Repositories
{
    public interface ITranslationRepository : IRepository<Translation>
    {
        Task<Translation> SaveTranslation(Translation dto, CancellationToken cancellationToken = default);
        Task<IEnumerable<Translation>> GetSavedTranslations(int userId, CancellationToken cancellationToken = default);

        /// <summary>Apaga a tradução salva só se ela pertencer ao usuário. Retorna false se não achou.</summary>
        Task<bool> DeleteSavedTranslation(int savedTranslationId, int userId, CancellationToken cancellationToken = default);
    }
}
