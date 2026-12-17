using FluentAssertions;
using Moq;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Domain.Enums;
using SmartDesk.Infrastructure.Services;
using SmartDesk.Tests.Helpers;

namespace SmartDesk.Tests.Services;

public class TicketServiceTests
{
    private readonly Mock<IMLService> _mlMock = new();
    private readonly Mock<INotificationService> _notifMock = new();
    private readonly Mock<IEmailService> _emailMock = new();
    private readonly Mock<ISettingsService> _settingsMock = new();

    private TicketService CreateService(out SmartDesk.Infrastructure.Data.AppDbContext db)
    {
        db = DbContextFactory.Create();
        _mlMock.Setup(m => m.PredictCategory(It.IsAny<string>())).Returns("Bug");
        _mlMock.Setup(m => m.PredictPriority(It.IsAny<string>())).Returns("Medium");
        _emailMock.Setup(m => m.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                  .Returns(Task.CompletedTask);
        _notifMock.Setup(m => m.SendAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>()))
                  .Returns(Task.CompletedTask);
        return new TicketService(db, _mlMock.Object, _notifMock.Object, _settingsMock.Object, _emailMock.Object);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static User MakeUser(string role = Roles.User, string firstName = "Alice") => new()
    {
        FirstName = firstName, LastName = "Test",
        Email = $"{Guid.NewGuid()}@test.com", Role = role
    };

    private static Ticket MakeTicket(Guid createdById, Guid? assignedToId = null,
        TicketStatus status = TicketStatus.Open) => new()
    {
        Title = "Login page broken",
        Description = "Users cannot log in after the latest deploy.",
        Status = status,
        CreatedById = createdById,
        AssignedToId = assignedToId
    };

    // ── GetAllAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_UserRole_OnlySeesOwnTickets()
    {
        var svc = CreateService(out var db);
        var user1 = MakeUser(); var user2 = MakeUser();
        db.Users.AddRange(user1, user2);
        db.Tickets.AddRange(MakeTicket(user1.Id), MakeTicket(user2.Id));
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(new TicketListRequest(), user1.Id, Roles.User);

        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetAllAsync_AgentRole_OnlySeesOwnAssignedTickets()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var otherAgent = MakeUser(Roles.Agent);
        db.Users.AddRange(user, agent, otherAgent);

        db.Tickets.AddRange(
            MakeTicket(user.Id, agent.Id),       // assigned to our agent — should appear
            MakeTicket(user.Id),                  // unassigned — should NOT appear
            MakeTicket(user.Id, otherAgent.Id)    // assigned to other agent — should NOT appear
        );
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(new TicketListRequest(), agent.Id, Roles.Agent);

        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAllAsync_AdminRole_SeesAllTickets()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        db.Users.AddRange(user, agent);
        db.Tickets.AddRange(MakeTicket(user.Id), MakeTicket(user.Id, agent.Id));
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(new TicketListRequest(), Guid.NewGuid(), Roles.Admin);

        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_SearchFilter_FiltersByTitle()
    {
        var svc = CreateService(out var db);
        var user = MakeUser();
        db.Users.Add(user);
        db.Tickets.AddRange(
            new Ticket { Title = "Login page broken", Description = "Cannot log in.", CreatedById = user.Id },
            new Ticket { Title = "Payment not working", Description = "Card declined always.", CreatedById = user.Id }
        );
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(
            new TicketListRequest { Search = "login" }, user.Id, Roles.Admin);

        result.Items.Should().HaveCount(1);
        result.Items[0].Title.Should().Be("Login page broken");
    }

    [Fact]
    public async Task GetAllAsync_SearchFilter_FiltersByDescription()
    {
        var svc = CreateService(out var db);
        var user = MakeUser();
        db.Users.Add(user);
        db.Tickets.AddRange(
            new Ticket { Title = "Issue A", Description = "password reset fails", CreatedById = user.Id },
            new Ticket { Title = "Issue B", Description = "unrelated problem here", CreatedById = user.Id }
        );
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(
            new TicketListRequest { Search = "password" }, user.Id, Roles.Admin);

        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAllAsync_UnassignedFilter_OnlyUnassignedTickets()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        db.Users.AddRange(user, agent);
        db.Tickets.AddRange(MakeTicket(user.Id), MakeTicket(user.Id, agent.Id));
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(
            new TicketListRequest { Unassigned = true }, Guid.NewGuid(), Roles.Admin);

        result.Items.Should().HaveCount(1);
        result.Items[0].AssignedTo.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_StatusFilter_FiltersCorrectly()
    {
        var svc = CreateService(out var db);
        var user = MakeUser();
        db.Users.Add(user);
        db.Tickets.AddRange(
            MakeTicket(user.Id, status: TicketStatus.Open),
            MakeTicket(user.Id, status: TicketStatus.Resolved)
        );
        await db.SaveChangesAsync();

        var result = await svc.GetAllAsync(
            new TicketListRequest { Status = TicketStatus.Open }, Guid.NewGuid(), Roles.Admin);

        result.Items.Should().HaveCount(1);
        result.Items[0].Status.Should().Be("Open");
    }

    // ── CreateAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_AutoAssignDisabled_NoAgentAssigned()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await svc.CreateAsync(
            new CreateTicketRequest { Title = "My ticket title", Description = "Some description text" },
            user.Id);

        result.AssignedTo.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_AutoAssignEnabled_AssignsLeastBusyAgent()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(true);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var agent = MakeUser(Roles.Agent, "BestAgent");
        db.Users.AddRange(user, agent);
        await db.SaveChangesAsync();

        var result = await svc.CreateAsync(
            new CreateTicketRequest { Title = "Need help now", Description = "Urgent issue details here" },
            user.Id);

        result.AssignedTo.Should().Be("BestAgent Test");
    }

    // ── UpdateStatusAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateStatusAsync_UserRole_ThrowsException()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var ticket = MakeTicket(user.Id);
        db.Users.Add(user);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.UpdateStatusAsync(
            ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.InProgress },
            user.Id, Roles.User);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Users cannot update*");
    }

    [Fact]
    public async Task UpdateStatusAsync_AgentOnAssignedTicket_UpdatesStatus()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id, agent.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await svc.UpdateStatusAsync(
            ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.InProgress },
            agent.Id, Roles.Agent);

        result.Status.Should().Be("InProgress");
    }

    [Fact]
    public async Task UpdateStatusAsync_ResolvedStatus_SetsResolvedAt()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var ticket = MakeTicket(user.Id);
        db.Users.Add(user);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        await svc.UpdateStatusAsync(
            ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.Resolved },
            Guid.NewGuid(), Roles.Admin);

        var saved = await db.Tickets.FindAsync(ticket.Id);
        saved!.ResolvedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateStatusAsync_AgentOnOtherAgentsTicket_ThrowsException()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var agent = MakeUser(Roles.Agent);
        var otherAgent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id, otherAgent.Id);
        db.Users.AddRange(user, agent, otherAgent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.UpdateStatusAsync(
            ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.InProgress },
            agent.Id, Roles.Agent);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Access denied*");
    }

    // ── AssignAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task AssignAsync_NonAgentUser_ThrowsException()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var ticket = MakeTicket(user.Id);
        db.Users.Add(user);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.AssignAsync(ticket.Id, user.Id);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*not an agent*");
    }

    [Fact]
    public async Task AssignAsync_ValidAgent_AssignsTicketSuccessfully()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var agent = MakeUser(Roles.Agent, "Charlie");
        var ticket = MakeTicket(user.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await svc.AssignAsync(ticket.Id, agent.Id);

        result.AssignedTo.Should().Be("Charlie Test");
    }

    // ── GetByIdAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_AgentRole_AccessDeniedForUnassignedTicket()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id); // unassigned — agent should NOT see it
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.GetByIdAsync(ticket.Id, agent.Id, Roles.Agent);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Access denied*");
    }

    [Fact]
    public async Task GetByIdAsync_UserRole_AccessDeniedForOthersTicket()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user1 = MakeUser(); var user2 = MakeUser();
        var ticket = MakeTicket(user1.Id);
        db.Users.AddRange(user1, user2);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.GetByIdAsync(ticket.Id, user2.Id, Roles.User);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Access denied*");
    }

    [Fact]
    public async Task GetByIdAsync_UserRole_HidesInternalComments()
    {
        _settingsMock.Setup(s => s.AutoAssignEnabled).Returns(false);
        var svc = CreateService(out var db);
        var user = MakeUser();
        var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        db.Comments.AddRange(
            new SmartDesk.Domain.Entities.Comment { Message = "Public reply", IsInternal = false, TicketId = ticket.Id, UserId = agent.Id },
            new SmartDesk.Domain.Entities.Comment { Message = "Internal note", IsInternal = true, TicketId = ticket.Id, UserId = agent.Id }
        );
        await db.SaveChangesAsync();

        var result = await svc.GetByIdAsync(ticket.Id, user.Id, Roles.User);

        result.Comments.Should().HaveCount(1);
        result.Comments[0].Message.Should().Be("Public reply");
    }
}
