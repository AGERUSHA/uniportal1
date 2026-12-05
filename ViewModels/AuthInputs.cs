using System.ComponentModel.DataAnnotations;

namespace UniPortal.ViewModels;

public class RegisterInput
{
    [Required(ErrorMessage = "Аты-жөніңізді жазыңыз")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Аты-жөні 3–80 таңба болуы керек")]
    [Display(Name = "Аты-жөні")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email міндетті")]
    [EmailAddress(ErrorMessage = "Email дұрыс емес")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөз міндетті")]
    [DataType(DataType.Password)]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөзді қайталаңыз")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Құпиясөздер сәйкес емес")]
    [Display(Name = "Құпиясөзді қайталау")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class SignInInput
{
    [Required(ErrorMessage = "Email міндетті")]
    [EmailAddress(ErrorMessage = "Email дұрыс емес")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпиясөз міндетті")]
    [DataType(DataType.Password)]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Мені есте сақта")]
    public bool Remember { get; set; }

    public string? ReturnUrl { get; set; }
}
