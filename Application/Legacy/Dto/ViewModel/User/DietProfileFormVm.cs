using Domain.Dr;
using Domain;
using System.ComponentModel.DataAnnotations;
using System;

namespace Application.Legacy.Dto.ViewModel.User;

public class DietProfileFormVm
{
    [Required(ErrorMessage = "نام را وارد کنید"), StringLength(200)]
    [Display(Name = "نام و نام خانوادگی")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نسبت را وارد کنید"), StringLength(100)]
    [Display(Name = "نسبت با صاحب حساب")]
    public string Relationship { get; set; } = string.Empty;

    [Display(Name = "جنسیت")]
    public Gender Gender { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "تاریخ تولد")]
    public DateTime? BirthDate { get; set; }
}
