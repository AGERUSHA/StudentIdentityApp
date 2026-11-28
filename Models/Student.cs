// Student — студенттер тізіміне арналған қарапайым модель.
// Бұл Identity пайдаланушысы емес, жай дерек: Students кестесінде сақталады.
using System.ComponentModel.DataAnnotations;

namespace StudentIdentityApp.Models;

public class Student
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Аты-жөнін енгізіңіз")]
    [StringLength(100)]
    [Display(Name = "Аты-жөні")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Топты енгізіңіз")]
    [StringLength(20)]
    [Display(Name = "Тобы")]
    public string Group { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email енгізіңіз")]
    [EmailAddress(ErrorMessage = "Email форматы дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}
