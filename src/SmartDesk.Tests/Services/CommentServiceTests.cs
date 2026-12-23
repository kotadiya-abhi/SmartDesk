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

public class CommentServiceTests
{
    private readonly Mock<INotificationService> _notifMock = new();
    private readonly Mock<IEmailService> _emailMock = new();

    private CommentService CreateService(out SmartDesk.Infrastructure.Data.AppDbContext db)
    {
        db = DbContextFactory.Create();
        _emailMock.Setup(m => m.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                  .Returns(Task.CompletedTask);
        _notifMock.Setup(m => m.SendAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>()))
                  .Returns(Task.CompletedTask);
        return new CommentService(db, _notifMock.Object, _emailMock.Object);
    }

    private static User MakeUser(string role = Roles.User) => new()
    {
        FirstName = "Test", LastName = "User",
        Email = $"{Guid.NewGuid()}@test.com", Role = role
    };

    private static Ticket MakeTicket(Guid createdById, Guid? assignedToId = null) => new()
    {
        Title = "Login broken",
        Description = "Cannot log in after deploy.",
        CreatedById = createdById,
        AssignedToId = assignedToId
    };

    [Fact]
    public async Task AddAsync_UserRole_CannotPostInternalComment()
    {
        var svc = CreateService(out var db);
        var user = MakeUser();
        var ticket = MakeTicket(user.Id);
        db.Users.Add(user);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Internal note", IsInternal = true },
            user.Id, Roles.User);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Users cannot post internal comments*");
    }

    [Fact]
    public async Task AddAsync_UserRole_CannotCommentOnOthersTicket()
    {
        var svc = CreateService(out var db);
        var owner = MakeUser(); var other = MakeUser();
        var ticket = MakeTicket(owner.Id);
        db.Users.AddRange(owner, other);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Hi there" },
            other.Id, Roles.User);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Access denied*");
    }

    [Fact]
    public async Task AddAsync_AgentRole_CannotCommentOnTicketNotAssignedToThem()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var act = async () => await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Not mine" },
            agent.Id, Roles.Agent);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("*Access denied*");
    }

    [Fact]
    public async Task AddAsync_AgentRole_CanPostInternalComment()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id, agent.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Internal note for team", IsInternal = true },
            agent.Id, Roles.Agent);

        result.IsInternal.Should().BeTrue();
        result.Message.Should().Be("Internal note for team");
    }

    [Fact]
    public async Task AddAsync_ValidPublicComment_ReturnsCommentResponse()
    {
        var svc = CreateService(out var db);
        var user = MakeUser();
        var ticket = MakeTicket(user.Id);
        db.Users.Add(user);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Any update on this?" },
            user.Id, Roles.User);

        result.Message.Should().Be("Any update on this?");
        result.IsInternal.Should().BeFalse();
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task AddAsync_AgentReplyToUserTicket_NotifiesTicketCreator()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id, agent.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "We are looking into it.", IsInternal = false },
            agent.Id, Roles.Agent);

        _notifMock.Verify(n => n.SendAsync(
            user.Id, It.IsAny<string>(), It.IsAny<string>(), NotificationType.CommentAdded),
            Times.Once);
    }

    [Fact]
    public async Task AddAsync_InternalComment_DoesNotNotifyTicketCreator()
    {
        var svc = CreateService(out var db);
        var user = MakeUser(); var agent = MakeUser(Roles.Agent);
        var ticket = MakeTicket(user.Id, agent.Id);
        db.Users.AddRange(user, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        await svc.AddAsync(
            ticket.Id,
            new AddCommentRequest { Message = "Team only note", IsInternal = true },
            agent.Id, Roles.Agent);

        // Internal comments must not send notification to the user
        _notifMock.Verify(n => n.SendAsync(
            user.Id, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>()),
            Times.Never);
    }
}
