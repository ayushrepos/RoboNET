using System.Net.Http.Headers;
using System.Text;

namespace RoboNET.Services
{
    public interface ISmsSender
    {
        bool IsLogOnly { get; }
        Task<bool> SendAsync(string phone, string message);
    }

    public class SmsSender : ISmsSender
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<SmsSender> _logger;

        public SmsSender(IConfiguration configuration, IHttpClientFactory httpClientFactory, IHostEnvironment environment, ILogger<SmsSender> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _environment = environment;
            _logger = logger;
        }

        public bool IsLogOnly => string.Equals(GetProvider(), "Log", StringComparison.OrdinalIgnoreCase);

        public async Task<bool> SendAsync(string phone, string message)
        {
            var provider = GetProvider();

            if (string.Equals(provider, "Log", StringComparison.OrdinalIgnoreCase))
            {
                if (!_environment.IsDevelopment())
                {
                    _logger.LogWarning("SMS provider 'Log' only works in Development. Configure Twilio to send verification codes.");
                    return false;
                }

                _logger.LogInformation("SMS to {Phone}: {Message}", phone, message);
                return true;
            }

            if (!string.Equals(provider, "Twilio", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Unknown SMS provider '{Provider}'. Set Sms:Provider to Log or Twilio.", provider);
                return false;
            }

            var accountSid = _configuration["Sms:Twilio:AccountSid"];
            var authToken = _configuration["Sms:Twilio:AuthToken"];
            var fromNumber = _configuration["Sms:Twilio:FromNumber"];

            if (string.IsNullOrWhiteSpace(accountSid) || string.IsNullOrWhiteSpace(authToken) || string.IsNullOrWhiteSpace(fromNumber))
            {
                _logger.LogWarning("Twilio SMS is selected but AccountSid, AuthToken, or FromNumber is missing.");
                return false;
            }

            var endpoint = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(accountSid)}/Messages.json";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(accountSid + ":" + authToken));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["From"] = fromNumber,
                ["To"] = phone,
                ["Body"] = message
            });

            try
            {
                var client = _httpClientFactory.CreateClient();
                using var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Twilio rejected the SMS request with status {StatusCode}.", (int)response.StatusCode);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not send the SMS through Twilio.");
                return false;
            }
        }

        private string GetProvider()
        {
            return (_configuration["Sms:Provider"] ?? "Log").Trim();
        }
    }
}
