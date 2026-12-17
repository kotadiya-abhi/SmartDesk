using SmartDesk.Domain.Common;

namespace SmartDesk.Domain.Entities;

public class Comment : BaseEntity
{
    public string Message { get; set; } = string.Empty;
    public bool IsInternal { get; set; } = false;

    // Foreign keys
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }

    // Navigation properties
    public Ticket Ticket { get; set; } = null!;
    public User User { get; set; } = null!;
}
