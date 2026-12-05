using System.ComponentModel.DataAnnotations;

namespace UniPortal.Domain;

/// <summary>
/// Студент туралы жазба (Students кестесі).
/// SearchKey — іздеуге арналған қосымша баған: аты, тегі және мамандығы кіші әріппен бір жолға жиналады.
/// </summary>
public class Student
{
    public int Id { get; set; }

    [MaxLength(60)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(60)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Specialty { get; set; } = string.Empty;

    public int Course { get; set; } = 1;

    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Аватардың салыстырмалы жолы, мысалы /media/avatars/xxxx.jpg. Сурет болмаса — null.</summary>
    [MaxLength(200)]
    public string? ProfileImagePath { get; set; }

    [MaxLength(300)]
    public string SearchKey { get; private set; } = string.Empty;

    public string DisplayName => $"{LastName} {FirstName}";

    public string Initials =>
        string.Concat(FirstName.Take(1).Concat(LastName.Take(1))).ToUpperInvariant();

    /// <summary>
    /// Аты/тегі/мамандығы өзгерген сайын шақырылады.
    /// ToLowerInvariant() .NET-те орындалады, сондықтан қазақ/орыс әріптері де дұрыс кішірейеді
    /// (SQLite-тің lower() функциясы тек латын әріптерін өзгертеді).
    /// </summary>
    public void RefreshSearchKey() =>
        SearchKey = $"{FirstName} {LastName} {Specialty}".Trim().ToLowerInvariant();
}
