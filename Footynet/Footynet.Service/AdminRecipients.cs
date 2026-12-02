using Footynet.Models;
using Footynet.Repository.Interfaces;
using Footynet.Service.Email;

namespace Footynet.Service;

// Who gets the emails meant for administrators (new club waiting for approval, new report)
public static class AdminRecipients
{
    // Configured addresses (App:AdminNotificationEmails) win: the seeded admin account may use an
    // address nobody reads. Without any, the admin accounts' own addresses are used.
    public static async Task<List<(string Email, string? Language)>> GetAsync(AppOptions options, IUserRepository users)
    {
        var configured = options.AdminNotificationEmails.Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
        if (configured.Count > 0)
            return configured.Select(email => (email.Trim(), (string?)"hr")).ToList();

        return (await users.GetActiveAdminsAsync()).Select(a => (a.Email, a.PreferredLanguage)).ToList();
    }

    public static string DisplayName(User? user) => user switch
    {
        Player p => $"{p.FirstName} {p.LastName}",
        Club c => c.Name,
        null => "—",
        _ => user.Email
    };
}
