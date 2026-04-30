using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class NetgsmSmsService : ISmsService
    {
        private const string NetgsmApiUrl = "https://api.netgsm.com.tr/sms/rest/v2/send";

        private readonly HttpClient _httpClient;
        private readonly SmsSettings _settings;
        private readonly ILogger<NetgsmSmsService> _logger;

        public NetgsmSmsService(
            HttpClient httpClient,
            IOptions<SmsSettings> settings,
            ILogger<NetgsmSmsService> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<bool> SendSmsAsync(string phoneNumber, string message, string sender)
        {
            try
            {
                string normalizedPhone = NormalizePhoneNumber(phoneNumber);
                if (string.IsNullOrEmpty(normalizedPhone))
                {
                    _logger.LogWarning("SMS gönderilemedi: Geçersiz telefon numarasý. Gelen: {Phone}", phoneNumber);
                    return false;
                }

                string msgHeader = string.IsNullOrEmpty(sender) ? _settings.MsgHeader : sender;

                var requestBody = new NetgsmSmsRequest
                {
                    MsgHeader = msgHeader,
                    Encoding = "TR",
                    Messages =
                    [
                        new NetgsmMessage
                        {
                            Msg = message,
                            No = normalizedPhone
                        }
                    ]
                };

                string json = JsonSerializer.Serialize(requestBody, NetgsmJsonContext.Default.NetgsmSmsRequest);

                using var request = new HttpRequestMessage(HttpMethod.Post, NetgsmApiUrl);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.UserCode}:{_settings.Password}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

                HttpResponseMessage response = await _httpClient.SendAsync(request);
                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    // Parse Netgsm response body to check actual result code
                    try
                    {
                        var netgsmResponse = JsonSerializer.Deserialize(responseBody, NetgsmJsonContext.Default.NetgsmSmsResponse);
                        if (netgsmResponse != null && !string.IsNullOrEmpty(netgsmResponse.Code))
                        {
                            if (netgsmResponse.Code == "00")
                            {
                                _logger.LogInformation("SMS basariyla gonderildi. Telefon: {Phone}, JobId: {JobId}", normalizedPhone, netgsmResponse.JobId);
                                return true;
                            }

                            _logger.LogWarning("Netgsm basarisiz yanit. Telefon: {Phone}, Code: {Code}, Description: {Description}",
                                normalizedPhone, netgsmResponse.Code, netgsmResponse.Description);
                            return false;
                        }
                    }
                    catch (JsonException)
                    {
                        // Response parse edilemedi — format beklenenden farklý
                    }

                    // Fallback: Response parse edilemedi veya code alaný boþ — HTTP 200 baþarýlý say ve logla
                    _logger.LogInformation("SMS gonderildi (HTTP 200, response parse edilemedi). Telefon: {Phone}, Response: {Response}", normalizedPhone, responseBody);
                    return true;
                }

                _logger.LogWarning("SMS gonderilemedi. Telefon: {Phone}, StatusCode: {StatusCode}, Response: {Response}",
                    normalizedPhone, response.StatusCode, responseBody);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMS gönderilirken hata oluþtu. Telefon: {Phone}", phoneNumber);
                return false;
            }
        }

        /// <summary>
        /// Telefon numarasýný 5XXXXXXXXX formatýna normalize eder.
        /// </summary>
        private static string NormalizePhoneNumber(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return string.Empty;

            string digits = new string(phone.Where(char.IsDigit).ToArray());

            if (digits.StartsWith("90") && digits.Length == 12)
                digits = digits[2..];

            if (digits.StartsWith('0') && digits.Length == 11)
                digits = digits[1..];

            if (digits.Length == 10 && digits.StartsWith('5'))
                return digits;

            return string.Empty;
        }
    }

    // JSON serialization models

    internal class NetgsmSmsRequest
    {
        [JsonPropertyName("msgheader")]
        public string MsgHeader { get; set; } = string.Empty;

        [JsonPropertyName("startdate")]
        public string StartDate { get; set; } = "";

        [JsonPropertyName("stopdate")]
        public string StopDate { get; set; } = "";

        [JsonPropertyName("appname")]
        public string AppName { get; set; } = "";

        [JsonPropertyName("iysfilter")]
        public string IysFilter { get; set; } = "";

        [JsonPropertyName("partnercode")]
        public string PartnerCode { get; set; } = "";

        [JsonPropertyName("encoding")]
        public string Encoding { get; set; } = "TR";

        [JsonPropertyName("messages")]
        public List<NetgsmMessage> Messages { get; set; } = [];
    }

    internal class NetgsmMessage
    {
        [JsonPropertyName("msg")]
        public string Msg { get; set; } = string.Empty;

        [JsonPropertyName("no")]
        public string No { get; set; } = string.Empty;
    }

    internal class NetgsmSmsResponse
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string JobId { get; set; } = string.Empty;
    }

    [JsonSerializable(typeof(NetgsmSmsRequest))]
    [JsonSerializable(typeof(NetgsmSmsResponse))]
    internal partial class NetgsmJsonContext : JsonSerializerContext
    {
    }
}
