using System.Text.RegularExpressions;
using Perfume.Domain.Common;
using Perfume.Domain.Exceptions;

namespace Perfume.Domain.ValueObjects;

public sealed record ShippingAddress
{
    private static readonly Regex EgyptianMobile =
        new(@"^01[0125][0-9]{8}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string FullName { get; }
    public string Phone { get; }
    public string Governorate { get; }
    public string City { get; }
    public string AddressLine { get; }
    public string? Notes { get; }

    // For EF Core
    private ShippingAddress()
    {
        FullName = string.Empty;
        Phone = string.Empty;
        Governorate = string.Empty;
        City = string.Empty;
        AddressLine = string.Empty;
    }

    public ShippingAddress(
        string fullName, string phone, string governorate,
        string city, string addressLine, string? notes = null)
    {
        FullName = Guard.NotEmpty(fullName, "Full name", 100);

        var normalizedPhone = (phone ?? string.Empty).Trim();
        if (!EgyptianMobile.IsMatch(normalizedPhone))
            throw new DomainException("Phone number is invalid.");
        Phone = normalizedPhone;

        Governorate = Guard.NotEmpty(governorate, "Governorate", 50);
        City = Guard.NotEmpty(city, "City", 80);
        AddressLine = Guard.NotEmpty(addressLine, "Address", 250);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : Guard.NotEmpty(notes, "Notes", 500);
    }
}
