namespace TT.Application.DTOs.Sale
{
    public class SaleCartResult
    {
        public bool Success => Errors.Count == 0;
        public int? SaleId { get; set; }
        public List<string> Errors { get; set; } = [];
        public List<string> Successes { get; set; } = [];
        public string Message => string.Join(" | ", Successes);

        /// <summary>
        /// Satýþ iptal edildiðinde markette ilaný olan cihaz ID'leri (tekrar market'e eklemek ister misiniz sorusu için)
        /// </summary>
        public List<int> MarketDeviceIds { get; set; } = [];
    }
}
