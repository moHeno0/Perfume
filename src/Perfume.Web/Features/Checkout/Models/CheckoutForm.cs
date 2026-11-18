using System.ComponentModel.DataAnnotations;

namespace Perfume.Web.Features.Checkout.Models;

public sealed class CheckoutForm
{
    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^01[0125][0-9]{8}$",
        ErrorMessage = "Enter a valid Egyptian mobile number, e.g. 01012345678.")]
    [Display(Name = "Mobile number")]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Governorate { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 2)]
    [Display(Name = "City / area")]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(250, MinimumLength = 5)]
    [Display(Name = "Address")]
    public string AddressLine { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Notes (optional)")]
    public string? Notes { get; set; }

    /// <summary>"cod" (cash on delivery) or "online".</summary>
    [Required, StringLength(10)]
    public string PaymentMethod { get; set; } = "cod";
}
