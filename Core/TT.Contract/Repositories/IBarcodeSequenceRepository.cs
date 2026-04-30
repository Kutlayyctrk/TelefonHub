namespace TT.Contract.Repositories
{
    public interface IBarcodeSequenceRepository
    {
        /// <summary>
        /// Generates the next globally unique barcode number in a transaction-safe manner.
        /// Format: TT-000000001
        /// </summary>
        Task<int> GetNextBarcodeNumberAsync();
    }
}
