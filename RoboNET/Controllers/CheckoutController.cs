using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;
using RoboNET.Services;

namespace RoboNET.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private const int OtpExpiryMinutes = 5;
        private const int ResendCooldownSeconds = 30;
        private const int MaxOtpAttempts = 5;
        private const int MinPhoneDigits = 7;
        private const int MaxPhoneDigits = 15;
        private static readonly Regex PhonePattern = new(@"^\+?[0-9][0-9\s().-]{5,22}$", RegexOptions.Compiled);

        private readonly StoreRepository _store;
        private readonly ISmsSender _sms;
        private readonly IHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public CheckoutController(StoreRepository store, ISmsSender sms, IHostEnvironment environment, IConfiguration configuration)
        {
            _store = store;
            _sms = sms;
            _environment = environment;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var items = await GetCartItemsAsync();
            if (items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            var details = CheckoutSession.GetDetails(HttpContext.Session) ?? new CheckoutDetails();
            if (string.IsNullOrWhiteSpace(details.Email))
            {
                details.Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            }

            return View(new CheckoutViewModel
            {
                Details = details,
                Items = items
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var items = await GetCartItemsAsync();
            if (items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            model ??= new CheckoutViewModel();
            model.Details ??= new CheckoutDetails();
            model.Items = items;
            TrimDetails(model.Details);
            ModelState.Clear();
            TryValidateModel(model);

            if (string.IsNullOrWhiteSpace(model.Details.FullName))
            {
                ModelState.AddModelError("Details.FullName", "Enter your full name.");
            }

            if (string.IsNullOrWhiteSpace(model.Details.Email))
            {
                ModelState.AddModelError("Details.Email", "Enter your email address.");
            }

            if (string.IsNullOrWhiteSpace(model.Details.AddressLine1))
            {
                ModelState.AddModelError("Details.AddressLine1", "Enter your address.");
            }

            if (string.IsNullOrWhiteSpace(model.Details.City))
            {
                ModelState.AddModelError("Details.City", "Enter your city.");
            }

            if (string.IsNullOrWhiteSpace(model.Details.State))
            {
                ModelState.AddModelError("Details.State", "Enter your state.");
            }

            if (string.IsNullOrWhiteSpace(model.Details.PostalCode))
            {
                ModelState.AddModelError("Details.PostalCode", "Enter your PIN code.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            CheckoutSession.SaveDetails(HttpContext.Session, model.Details);
            return RedirectToAction(nameof(Verify));
        }

        [HttpGet]
        public async Task<IActionResult> Verify()
        {
            var details = CheckoutSession.GetDetails(HttpContext.Session);
            if (details == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var items = await GetCartItemsAsync();
            if (items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(BuildVerifyModel(details, items));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendOtp(PhoneOtpViewModel model)
        {
            var details = CheckoutSession.GetDetails(HttpContext.Session);
            if (details == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var items = await GetCartItemsAsync();
            if (items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            var phoneInput = (model.Phone ?? string.Empty).Trim();
            var normalizedPhone = NormalizePhone(phoneInput);
            if (!IsValidPhone(phoneInput, normalizedPhone))
            {
                ModelState.AddModelError("Phone", "Enter a valid phone number.");
                return View("Verify", BuildPhoneModel(details, items, phoneInput));
            }

            var existing = CheckoutSession.GetOtp(HttpContext.Session);
            if (existing != null && existing.Phone == normalizedPhone && !CanResend(existing, DateTime.UtcNow))
            {
                TempData["CheckoutError"] = "A code was already sent to this number. Please wait before requesting another one.";
                return RedirectToAction(nameof(Verify));
            }

            if (!await SendCodeAsync(normalizedPhone))
            {
                ModelState.AddModelError(string.Empty, "We couldn't send the code right now. Please try again.");
                return View("Verify", BuildPhoneModel(details, items, phoneInput));
            }

            return RedirectToAction(nameof(Verify));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp()
        {
            var details = CheckoutSession.GetDetails(HttpContext.Session);
            if (details == null)
            {
                return RedirectToAction(nameof(Index));
            }

            if ((await GetCartItemsAsync()).Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            var otp = CheckoutSession.GetOtp(HttpContext.Session);
            if (otp == null)
            {
                return RedirectToAction(nameof(Verify));
            }

            var now = DateTime.UtcNow;
            if (!CanResend(otp, now))
            {
                var wait = Math.Max(1, (int)Math.Ceiling((otp.SentAtUtc.AddSeconds(ResendCooldownSeconds) - now).TotalSeconds));
                TempData["CheckoutError"] = $"Please wait {wait} seconds before requesting another code.";
                return RedirectToAction(nameof(Verify));
            }

            if (!await SendCodeAsync(otp.Phone))
            {
                TempData["CheckoutError"] = "We couldn't send the code right now. Please try again.";
                return RedirectToAction(nameof(Verify));
            }

            TempData["CheckoutMessage"] = "We sent a new 6-digit code to your phone.";
            return RedirectToAction(nameof(Verify));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePhone()
        {
            CheckoutSession.ClearOtp(HttpContext.Session);
            return RedirectToAction(nameof(Verify));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(PhoneOtpViewModel model)
        {
            var details = CheckoutSession.GetDetails(HttpContext.Session);
            if (details == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var items = await GetCartItemsAsync();
            if (items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            var otp = CheckoutSession.GetOtp(HttpContext.Session);
            if (otp == null)
            {
                return RedirectToAction(nameof(Verify));
            }

            var entered = (model.Otp ?? string.Empty).Trim();
            var now = DateTime.UtcNow;

            if (otp.IsLocked)
            {
                return View("Verify", BuildVerifyModel(details, items));
            }

            if (now >= otp.ExpiresAtUtc)
            {
                return View("Verify", BuildVerifyModel(details, items));
            }

            if (!Regex.IsMatch(entered, @"^[0-9]{6}$"))
            {
                ModelState.AddModelError("Otp", "Enter the 6-digit code.");
                return View("Verify", WithOtp(BuildVerifyModel(details, items), entered));
            }

            if (!string.Equals(entered, otp.Code, StringComparison.Ordinal))
            {
                otp.FailedAttempts++;
                var tooManyAttempts = otp.FailedAttempts >= MaxOtpAttempts;
                if (tooManyAttempts)
                {
                    otp.IsLocked = true;
                }

                CheckoutSession.SaveOtp(HttpContext.Session, otp);
                if (tooManyAttempts)
                {
                    return View("Verify", BuildVerifyModel(details, items));
                }

                ModelState.AddModelError(string.Empty, "That code is incorrect. Check the code and try again.");
                return View("Verify", WithOtp(BuildVerifyModel(details, items), entered));
            }

            try
            {
                var order = await _store.PlaceOrderAsync(details, otp.Phone, items.ToDictionary(item => item.Product.Id, item => item.Quantity));
                Cart.Clear(HttpContext.Session);
                CheckoutSession.CompleteOrder(HttpContext.Session, order.Id);
                return RedirectToAction(nameof(Confirmed));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Verify", WithOtp(BuildVerifyModel(details, items), entered));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Confirmed()
        {
            var orderId = CheckoutSession.GetLastOrderId(HttpContext.Session);
            if (orderId == null)
            {
                return RedirectToAction("Index", "Cart");
            }

            var order = await _store.GetOrderAsync(orderId.Value);
            if (order == null)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(order);
        }

        private async Task<List<CartItem>> GetCartItemsAsync()
        {
            var cart = Cart.Get(HttpContext.Session);
            var items = new List<CartItem>();

            foreach (var entry in cart)
            {
                if (entry.Value <= 0)
                {
                    continue;
                }

                var product = await _store.GetProductAsync(entry.Key);
                if (product == null)
                {
                    continue;
                }

                items.Add(new CartItem { Product = product, Quantity = entry.Value });
            }

            return items;
        }

        private async Task<bool> SendCodeAsync(string normalizedPhone)
        {
            var code = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
            var message = $"Your RoboNET verification code is {code}. It is valid for {OtpExpiryMinutes} minutes. Do not share this code with anyone.";
            if (!await _sms.SendAsync(normalizedPhone, message))
            {
                return false;
            }

            var now = DateTime.UtcNow;
            CheckoutSession.SaveOtp(HttpContext.Session, new PhoneOtpSession
            {
                Phone = normalizedPhone,
                Code = code,
                SentAtUtc = now,
                ExpiresAtUtc = now.AddMinutes(OtpExpiryMinutes),
                FailedAttempts = 0
            });

            return true;
        }

        private static PhoneOtpViewModel BuildPhoneModel(CheckoutDetails details, List<CartItem> items, string phone)
        {
            return new PhoneOtpViewModel
            {
                Details = details,
                Items = items,
                Phone = phone
            };
        }

        private PhoneOtpViewModel BuildVerifyModel(CheckoutDetails details, List<CartItem> items)
        {
            var model = new PhoneOtpViewModel { Details = details, Items = items };
            var otp = CheckoutSession.GetOtp(HttpContext.Session);
            if (otp == null)
            {
                return model;
            }

            var now = DateTime.UtcNow;
            model.OtpSent = true;
            model.OtpLocked = otp.IsLocked;
            model.OtpExpired = !otp.IsLocked && now >= otp.ExpiresAtUtc;
            model.MaskedPhone = MaskPhone(otp.Phone);
            model.CanResend = CanResend(otp, now);
            model.SecondsUntilResend = model.CanResend
                ? 0
                : Math.Max(1, (int)Math.Ceiling((otp.SentAtUtc.AddSeconds(ResendCooldownSeconds) - now).TotalSeconds));

            if (!otp.IsLocked && !model.OtpExpired && _environment.IsDevelopment() && _sms.IsLogOnly)
            {
                model.DevOtpCode = otp.Code;
            }

            return model;
        }

        private static PhoneOtpViewModel WithOtp(PhoneOtpViewModel model, string otp)
        {
            model.Otp = otp;
            return model;
        }

        private static bool CanResend(PhoneOtpSession otp, DateTime now)
        {
            return otp.IsLocked || otp.ExpiresAtUtc <= now || now >= otp.SentAtUtc.AddSeconds(ResendCooldownSeconds);
        }

        private static void TrimDetails(CheckoutDetails details)
        {
            details.FullName = (details.FullName ?? string.Empty).Trim();
            details.Email = (details.Email ?? string.Empty).Trim();
            details.AddressLine1 = (details.AddressLine1 ?? string.Empty).Trim();
            details.AddressLine2 = string.IsNullOrWhiteSpace(details.AddressLine2) ? null : details.AddressLine2.Trim();
            details.City = (details.City ?? string.Empty).Trim();
            details.State = (details.State ?? string.Empty).Trim();
            details.PostalCode = (details.PostalCode ?? string.Empty).Trim();
        }

        private bool IsValidPhone(string input, string normalized)
        {
            if (!PhonePattern.IsMatch(input))
            {
                return false;
            }

            var digits = new string(normalized.Where(char.IsDigit).ToArray());
            return digits.Length >= MinPhoneDigits && digits.Length <= MaxPhoneDigits;
        }

        private string NormalizePhone(string input)
        {
            var trimmed = (input ?? string.Empty).Trim();
            var digits = new string(trimmed.Where(char.IsDigit).ToArray());

            if (trimmed.StartsWith("+"))
            {
                return "+" + digits;
            }

            if (digits.StartsWith("00") && digits.Length > 2)
            {
                return "+" + digits[2..];
            }

            var countryCode = new string((_configuration["Sms:DefaultCountryCode"] ?? string.Empty)
                .Where(character => char.IsDigit(character) || character == '+')
                .ToArray());
            if (countryCode.Length == 0)
            {
                return "+" + digits;
            }

            var countryDigits = countryCode.TrimStart('+');
            if (digits.StartsWith(countryDigits) && digits.Length == countryDigits.Length + 10)
            {
                return "+" + digits;
            }

            return (countryCode.StartsWith("+") ? countryCode : "+" + countryCode) + digits;
        }

        private static string MaskPhone(string phone)
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length <= 4)
            {
                return digits;
            }

            return new string('*', Math.Min(6, digits.Length - 4)) + digits[^4..];
        }
    }
}
