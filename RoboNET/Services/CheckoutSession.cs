using System.Text.Json;
using RoboNET.Models;

namespace RoboNET.Services
{
    public static class CheckoutSession
    {
        private const string DetailsKey = "robonet_checkout_details";
        private const string OtpKey = "robonet_checkout_otp";
        private const string LastOrderKey = "robonet_last_order";

        public static CheckoutDetails? GetDetails(ISession session)
        {
            var json = session.GetString(DetailsKey);
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<CheckoutDetails>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public static void SaveDetails(ISession session, CheckoutDetails details)
        {
            session.SetString(DetailsKey, JsonSerializer.Serialize(details));
        }

        public static PhoneOtpSession? GetOtp(ISession session)
        {
            var json = session.GetString(OtpKey);
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<PhoneOtpSession>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public static void SaveOtp(ISession session, PhoneOtpSession otp)
        {
            session.SetString(OtpKey, JsonSerializer.Serialize(otp));
        }

        public static void ClearOtp(ISession session)
        {
            session.Remove(OtpKey);
        }

        public static void ClearDetails(ISession session)
        {
            session.Remove(DetailsKey);
        }

        public static void CompleteOrder(ISession session, int orderId)
        {
            session.Remove(OtpKey);
            session.Remove(DetailsKey);
            session.SetString(LastOrderKey, orderId.ToString());
        }

        public static int? GetLastOrderId(ISession session)
        {
            var value = session.GetString(LastOrderKey);
            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
