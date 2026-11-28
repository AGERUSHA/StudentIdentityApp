// LoginViewModel — кіру формасының деректері.
using System.ComponentModel.DataAnnotations;

namespace StudentIdentityApp.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email енгізіңіз")]
    [EmailAddress(ErrorMessage = "Email форматы дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөзді енгізіңіз")]
    [DataType(DataType.Password)]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = string.Empty;

    // true болса, cookie браузер жабылғаннан кейін де сақталады.
    [Display(Name = "Мені есте сақта")]
    public bool RememberMe { get; set; }
}
