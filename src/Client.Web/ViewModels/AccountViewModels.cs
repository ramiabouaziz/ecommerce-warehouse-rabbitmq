namespace OnlineStore.Web.ViewModels;
public sealed class RegisterVm
{
    [Required, StringLength(120), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, Phone, StringLength(30)] public string Phone { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
}
public sealed class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Display(Name = "Keep me signed in")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public sealed class ForgotPasswordVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
}
public sealed class ResetPasswordVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Token { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
}
public sealed class ProfileVm
{
    [Required, StringLength(120), Display(Name = "Full name")] public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    [Required, Phone, StringLength(30)] public string Phone { get; set; } = "";
}
public sealed class ChangePasswordVm
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10), DataType(DataType.Password), Display(Name = "New password")] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword)), DataType(DataType.Password), Display(Name = "Confirm new password")] public string ConfirmPassword { get; set; } = "";
}
public sealed class AddressVm
{
    public Guid? Id { get; set; }
    [Required, StringLength(40)] public string Label { get; set; } = "Home";
    [Required, StringLength(120)] public string Recipient { get; set; } = "";
    [Required, Phone, StringLength(30)] public string Phone { get; set; } = "";
    [Required, StringLength(200), Display(Name = "Street address")] public string Line1 { get; set; } = "";
    [StringLength(200), Display(Name = "Apartment, floor, building (optional)")] public string? Line2 { get; set; }
    [Required, StringLength(80)] public string City { get; set; } = "";
    [Required, StringLength(80), Display(Name = "Region / governorate")] public string Region { get; set; } = "";
    [StringLength(20), Display(Name = "Postal code")] public string PostalCode { get; set; } = "";
    [Required, StringLength(80)] public string Country { get; set; } = "Lebanon";
    [Display(Name = "Use as my default address")] public bool IsDefault { get; set; }
}
