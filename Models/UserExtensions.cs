using System.Security.Claims;

namespace TicketTracker.Models;

public static class UserExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole("Admin") || user.IsInRole("Agent");
}