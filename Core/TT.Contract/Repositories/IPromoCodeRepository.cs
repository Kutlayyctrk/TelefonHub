using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IPromoCodeRepository : IRepository<PromoCode>
    {
        Task<PromoCode?> GetByCodeAsync(string code);
    }
}
