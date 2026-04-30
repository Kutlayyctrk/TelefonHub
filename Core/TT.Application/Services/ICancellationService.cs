using TT.Application.DTOs.Cancellation;

namespace TT.Application.Services
{
    public interface ICancellationService
    {
        Task<AllCancellationsViewModel> GetAllCancellationsAsync();
    }
}
