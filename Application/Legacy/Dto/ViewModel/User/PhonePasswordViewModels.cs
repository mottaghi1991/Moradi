using Application.Legacy.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Application.Legacy.Dto.ViewModel.User;

public sealed class PhonePasswordLoginViewModel
{
    [Required(ErrorMessage = "شماره موبایل الزامی است")]
    [IranianPhoneNumber]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز عبور الزامی است")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class SetPhonePasswordViewModel
{
    [Required(ErrorMessage = "رمز عبور را وارد کنید")]
    [MinLength(6, ErrorMessage = "رمز عبور باید حداقل ۶ نویسه باشد")]
    [MaxLength(100, ErrorMessage = "رمز عبور نمی‌تواند بیشتر از ۱۰۰ نویسه باشد")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تکرار رمز عبور را وارد کنید")]
    [Compare(nameof(Password), ErrorMessage = "رمزهای عبور یکسان نیستند")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ChangePhonePasswordViewModel
{
    [Required(ErrorMessage = "رمز فعلی را وارد کنید")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز جدید را وارد کنید")]
    [MinLength(6, ErrorMessage = "رمز عبور باید حداقل ۶ نویسه باشد")]
    [MaxLength(100, ErrorMessage = "رمز عبور نمی‌تواند بیشتر از ۱۰۰ نویسه باشد")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "تکرار رمز جدید را وارد کنید")]
    [Compare(nameof(NewPassword), ErrorMessage = "رمزهای عبور یکسان نیستند")]
    [DataType(DataType.Password)]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
