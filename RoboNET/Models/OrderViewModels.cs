using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace RoboNET.Models
{
    public class CheckoutDetails
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(120, ErrorMessage = "Full name must be 120 characters or fewer.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150, ErrorMessage = "Email must be 150 characters or fewer.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your address.")]
        [StringLength(200, ErrorMessage = "Address must be 200 characters or fewer.")]
        [Display(Name = "Address")]
        public string AddressLine1 { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Address line 2 must be 200 characters or fewer.")]
        [Display(Name = "Apartment, suite, landmark (optional)")]
        public string? AddressLine2 { get; set; }

        [Required(ErrorMessage = "Enter your city.")]
        [StringLength(100, ErrorMessage = "City must be 100 characters or fewer.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your state.")]
        [StringLength(100, ErrorMessage = "State must be 100 characters or fewer.")]
        public string State { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your PIN code.")]
        [StringLength(20, ErrorMessage = "PIN code must be 20 characters or fewer.")]
        [Display(Name = "PIN code")]
        public string PostalCode { get; set; } = string.Empty;
    }

    public class CheckoutViewModel
    {
        public CheckoutDetails Details { get; set; } = new();
        public List<CartItem> Items { get; set; } = new();
        public decimal Total => Items.Sum(item => item.LineTotal);
    }

    public class PhoneOtpViewModel
    {
        public string? Phone { get; set; }
        public string? Otp { get; set; }
        public bool OtpSent { get; set; }
        public bool OtpLocked { get; set; }
        public bool OtpExpired { get; set; }
        public bool CanResend { get; set; }
        public int SecondsUntilResend { get; set; }
        public string MaskedPhone { get; set; } = string.Empty;
        public string? DevOtpCode { get; set; }
        public CheckoutDetails Details { get; set; } = new();
        public List<CartItem> Items { get; set; } = new();
        public decimal Total => Items.Sum(item => item.LineTotal);
    }

    public class PhoneOtpSession
    {
        public string Phone { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public DateTime SentAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public int FailedAttempts { get; set; }
        public bool IsLocked { get; set; }
    }

    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public bool PhoneVerified { get; set; }
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "Cash on Delivery";
        public decimal Subtotal { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
        public List<OrderItem> Items { get; set; } = new();

        public string SubtotalText => "$" + Subtotal.ToString("0.00", CultureInfo.InvariantCulture);
        public string TotalText => "$" + Total.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }

        public string UnitPriceText => "$" + UnitPrice.ToString("0.00", CultureInfo.InvariantCulture);
        public string LineTotalText => "$" + LineTotal.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public class AdminOrderListViewModel
    {
        public List<Order> Orders { get; set; } = new();
    }
}
