namespace OnlineStore.Web.ViewModels;

public sealed class GoogleRegistrationVm
{
    [Required, StringLength(120), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, Phone, StringLength(30)] public string Phone { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed record GoogleAccountVm(bool Available, bool Linked, bool HasPassword);

public sealed class SetPasswordVm
{
    [Required, StringLength(100, MinimumLength = 10), DataType(DataType.Password), Display(Name = "New password")]
    public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class LocationLookupVm
{
    [Required, Range(-90, 90)] public double? Latitude { get; set; }
    [Required, Range(-180, 180)] public double? Longitude { get; set; }
}

public sealed record SuggestedAddress(string Line1, string City, string Region, string PostalCode, string Country);
