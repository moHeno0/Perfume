using System.ComponentModel.DataAnnotations;

namespace Perfume.Web.Features.Manage.Models;

public sealed record ManageIndexViewModel(string FullName, string Email, bool EmailConfirmed);

public sealed class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), StringLength(128)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(128, MinimumLength = 10)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
