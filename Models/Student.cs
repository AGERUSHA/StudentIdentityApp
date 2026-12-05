// Student — студенттер тізіміне арналған модель.
// Бұл Identity пайдаланушысы емес, жай дерек: Students кестесінде сақталады.
// 6-апта: FullName орнына FirstName + LastName, жаңа Specialty (мамандық) және ProfileImagePath (аватар) өрістері.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentIdentityApp.Models;

public class Student
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Атын енгізіңіз")]
    [StringLength(50)]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Тегін енгізіңіз")]
    [StringLength(50)]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Мамандықты енгізіңіз")]
    [StringLength(100)]
    [Display(Name = "Мамандығы")]
    public string Specialty { get; set; } = string.Empty;

    [Required(ErrorMessage = "Топты енгізіңіз")]
    [StringLength(20)]
    [Display(Name = "Тобы")]
    public string Group { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email енгізіңіз")]
    [EmailAddress(ErrorMessage = "Email форматы дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    // Аватардың салыстырмалы жолы, мысалы: /uploads/students/3f2a...png
    // Сурет жүктелмесе null болады (nullable).
    [StringLength(200)]
    public string? ProfileImagePath { get; set; }

    // Дерекқорда сақталмайды, тек көрсету үшін.
    [NotMapped]
    [Display(Name = "Аты-жөні")]
    public string FullName => $"{FirstName} {LastName}";

    // Сурет жоқ болғанда шығатын бас әріптер, мысалы "АС".
    [NotMapped]
    public string Initials =>
        $"{(FirstName.Length > 0 ? FirstName[0] : ' ')}{(LastName.Length > 0 ? LastName[0] : ' ')}".Trim().ToUpperInvariant();
}
