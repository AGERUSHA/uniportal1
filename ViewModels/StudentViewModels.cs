using System.ComponentModel.DataAnnotations;
using UniPortal.Domain;
using UniPortal.Infrastructure;

namespace UniPortal.ViewModels;

/// <summary>Тізім беті: ағымдағы бет + іздеу сөзі (бет сілтемелеріне қайта беріледі).</summary>
public class StudentListViewModel
{
    public required PagedResult<Student> Result { get; init; }
    public string? Q { get; init; }
}

/// <summary>
/// Create/Edit формасы. Student моделі формаға тікелей байланыстырылмайды (over-posting болмауы үшін):
/// пайдаланушы тек осы өрістерді жібере алады, ProfileImagePath пен SearchKey-ді сервер өзі қояды.
/// </summary>
public class StudentFormInput
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Атын жазыңыз"), StringLength(60)]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Тегін жазыңыз"), StringLength(60)]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Мамандықты жазыңыз"), StringLength(120)]
    [Display(Name = "Мамандығы")]
    public string Specialty { get; set; } = string.Empty;

    [Range(1, 4, ErrorMessage = "Курс 1–4 аралығында")]
    [Display(Name = "Курсы")]
    public int Course { get; set; } = 1;

    [Required(ErrorMessage = "Email міндетті"), EmailAddress(ErrorMessage = "Email дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Профиль суреті")]
    public IFormFile? Avatar { get; set; }

    /// <summary>Тек көрсету үшін (Edit бетінде ағымдағы сурет).</summary>
    public string? CurrentImagePath { get; set; }

    public static StudentFormInput From(Student s) => new()
    {
        Id = s.Id, FirstName = s.FirstName, LastName = s.LastName, Specialty = s.Specialty,
        Course = s.Course, Email = s.Email, CurrentImagePath = s.ProfileImagePath
    };

    public void ApplyTo(Student s)
    {
        s.FirstName = FirstName.Trim();
        s.LastName = LastName.Trim();
        s.Specialty = Specialty.Trim();
        s.Course = Course;
        s.Email = Email.Trim();
    }
}
