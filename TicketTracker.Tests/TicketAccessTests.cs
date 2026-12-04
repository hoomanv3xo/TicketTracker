using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using TicketTracker.Models;
using Xunit;

namespace TicketTracker.Tests;

public class TicketAccessTests
{
    // ---------- helpers ----------

    private static Ticket MakeTicket(int id, string? ownerId) => new()
    {
        Id = id,
        Title = $"Ticket {id}",
        Description = "test",
        CreatedByUserId = ownerId
    };

    private static ClaimsPrincipal MakeUser(string? userId, params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId != null) claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    // ---------- CanView ----------

    [Theory]
    [InlineData("someone-else")]
    [InlineData(null)]
    public void Staff_CanView_AnyTicket(string? ownerId)
    {
        var ticket = MakeTicket(1, ownerId);
        Assert.True(TicketAccess.CanView(ticket, "staff-1", isStaff: true));
    }

    [Fact]
    public void Owner_CanView_TheirOwnTicket()
    {
        var ticket = MakeTicket(1, "user-1");
        Assert.True(TicketAccess.CanView(ticket, "user-1", isStaff: false));
    }

    [Fact]
    public void NonOwner_CannotView_SomeoneElsesTicket()
    {
        var ticket = MakeTicket(1, "user-1");
        Assert.False(TicketAccess.CanView(ticket, "user-2", isStaff: false));
    }

    [Fact]
    public void NonStaff_CannotView_TicketWithNoOwner()
    {
        var legacyTicket = MakeTicket(1, null);   // created before owners were tracked
        Assert.False(TicketAccess.CanView(legacyTicket, "user-1", isStaff: false));
    }

    [Fact]
    public void Anonymous_CannotView_TicketWithNoOwner()
    {
        // Guards the null == null trap: no user must never "match" an unowned ticket.
        var legacyTicket = MakeTicket(1, null);
        Assert.False(TicketAccess.CanView(legacyTicket, null, isStaff: false));
    }

    // ---------- VisibleTo ----------

    private static List<Ticket> SampleTickets() => new()
    {
        MakeTicket(1, "user-1"),
        MakeTicket(2, "user-2"),
        MakeTicket(3, "user-1"),
        MakeTicket(4, null)
    };

    [Fact]
    public void VisibleTo_Staff_SeesEveryTicket()
    {
        var result = TicketAccess.VisibleTo(SampleTickets().AsQueryable(), "staff-1", isStaff: true).ToList();
        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void VisibleTo_User_SeesOnlyTheirOwnTickets()
    {
        var result = TicketAccess.VisibleTo(SampleTickets().AsQueryable(), "user-1", isStaff: false).ToList();
        Assert.Equal(new[] { 1, 3 }, result.Select(t => t.Id).OrderBy(i => i));
    }

    [Fact]
    public void VisibleTo_User_DoesNotSeeUnownedTickets()
    {
        var result = TicketAccess.VisibleTo(SampleTickets().AsQueryable(), "user-1", isStaff: false).ToList();
        Assert.DoesNotContain(result, t => t.CreatedByUserId == null);
    }

    [Fact]
    public void VisibleTo_Anonymous_SeesNothing()
    {
        var result = TicketAccess.VisibleTo(SampleTickets().AsQueryable(), null, isStaff: false).ToList();
        Assert.Empty(result);
    }

    // ---------- UserExtensions ----------

    [Fact]
    public void GetUserId_ReturnsTheNameIdentifierClaim()
    {
        Assert.Equal("user-1", MakeUser("user-1").GetUserId());
    }

    [Fact]
    public void GetUserId_ReturnsNull_WhenThereIsNoIdClaim()
    {
        Assert.Null(MakeUser(null).GetUserId());
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Agent", true)]
    [InlineData("Viewer", false)]
    public void IsStaff_OnlyForAdminAndAgentRoles(string role, bool expected)
    {
        Assert.Equal(expected, MakeUser("user-1", role).IsStaff());
    }

    [Fact]
    public void IsStaff_IsFalse_WhenUserHasNoRoles()
    {
        Assert.False(MakeUser("user-1").IsStaff());
    }
}