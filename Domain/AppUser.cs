using Microsoft.AspNetCore.Identity;

namespace UniPortal.Domain;

/// <summary>
/// Жүйе пайдаланушысы. IdentityUser-дің стандартты өрістеріне (Email, PasswordHash, LockoutEnd ...)
/// толық аты-жөні қосылған.
/// </summary>
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
