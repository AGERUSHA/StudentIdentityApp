// RegisterViewModel — тіркелу формасының деректері.
// Модельге (ApplicationUser) тікелей байланбаймыз: формада тек керек өрістер болады,
// ал Role сияқты өріс мүлдем жоқ — рөлді тек сервер береді.
using System.ComponentModel.DataAnnotations;

namespace StudentIdentityApp.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Email енгізіңіз")]
    [EmailAddress(ErrorMessage = "Email форматы дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Атыңызды енгізіңіз")]
    [StringLength(50)]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Тегіңізді енгізіңіз")]
    [StringLength(50)]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөзді енгізіңіз")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Құпиясөз кемінде 8 таңбадан тұруы керек")]
    [DataType(DataType.Password)]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөзді қайталаңыз")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Құпиясөздер сәйкес келмейді")]
    [Display(Name = "Құпиясөзді растау")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
