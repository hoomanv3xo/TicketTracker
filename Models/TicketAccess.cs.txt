namespace TicketTracker.Models;

public static class TicketAccess
{
    // Admins and Agents see every ticket; everyone else sees only their own.
    public static bool CanView(Ticket ticket, string? userId, bool isStaff) =>
        isStaff || (userId != null && ticket.CreatedByUserId == userId);

    public static IQueryable<Ticket> VisibleTo(IQueryable<Ticket> tickets, string? userId, bool isStaff)
    {
        if (isStaff) return tickets;
        if (userId == null) return tickets.Where(t => false);
        return tickets.Where(t => t.CreatedByUserId == userId);
    }
}