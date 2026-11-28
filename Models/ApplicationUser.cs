// ApplicationUser — жүйедегі пайдаланушы.
// IdentityUser-ден мұраланады: Email, PasswordHash, UserName т.б. өрістер дайын келеді,
// біз оған тек өзімізге керек FirstName және LastName өрістерін қосамыз.
// Бұл өрістер AspNetUsers кестесінде жаңа бағандар болып сақталады.
using Microsoft.AspNetCore.Identity;

namespace StudentIdentityApp.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;
}
