using FluentAssertions;
using SmartDesk.Application.DTOs;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Infrastructure.Data;
using SmartDesk.Infrastructure.Services;
using SmartDesk.Tests.Helpers;

namespace SmartDesk.Tests.Services;

public class AttachmentServiceTests
{
    private readonly AppDbContext _db = DbContextFactory.Create();
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly Guid _agentId = Guid.NewGuid();

    private async Task<Ticket> AddTicketAsync(Guid? assignedToId = null)
    {
        var ticket = new Ticket
        {
            Title = "Printer broken", Description = "It does not print.",
            CreatedById = _ownerId, AssignedToId = assignedToId
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return ticket;
    }

    [Theory]
    [InlineData(Roles.User)]
    [InlineData(Roles.Agent)]
    public async Task GetByTicketAsync_SomeoneElse_IsDenied(string role)
    {
        var ticket = await AddTicketAsync(_agentId);
        var svc = new AttachmentService(_db);

        var act = () => svc.GetByTicketAsync(ticket.Id, Guid.NewGuid(), role);

        await act.Should().ThrowAsync<Exception>().WithMessage("*Access denied*");
    }

    [Fact]
    public async Task UploadAsync_SomeoneElse_IsDenied()
    {
        var ticket = await AddTicketAsync();
        var svc = new AttachmentService(_db);
        var file = new UploadFileRequest
        {
            FileName = "a.txt", ContentType = "text/plain", FileSize = 1, Content = new MemoryStream([1])
        };

        var act = () => svc.UploadAsync(ticket.Id, file, Guid.NewGuid(), Roles.User);

        await act.Should().ThrowAsync<Exception>().WithMessage("*Access denied*");
    }

    [Fact]
    public async Task DownloadAsync_AttachmentFromAnotherTicket_IsNotFound()
    {
        var ticket = await AddTicketAsync();
        var otherTicket = await AddTicketAsync();
        var attachment = new Attachment
        {
            FileName = "a.txt", FilePath = "a.txt", ContentType = "text/plain",
            TicketId = otherTicket.Id, UploadedById = _ownerId
        };
        _db.Attachments.Add(attachment);
        await _db.SaveChangesAsync();
        var svc = new AttachmentService(_db);

        var act = () => svc.DownloadAsync(ticket.Id, attachment.Id, _ownerId, Roles.User);

        await act.Should().ThrowAsync<Exception>().WithMessage("*Attachment not found*");
    }
}
