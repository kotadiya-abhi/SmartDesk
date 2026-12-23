using SmartDesk.Domain.Common;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Enums;

namespace SmartDesk.Domain.Entities;

public class Ticket : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TicketCategory Category { get; set; } = TicketCategory.Bug;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public DateTime? ResolvedAt { get; set; }

    // Foreign keys
    public Guid CreatedById { get; set; }
    public Guid? AssignedToId { get; set; }

    // Navigation properties
    public User CreatedBy { get; set; } = null!;
    public User? AssignedTo { get; set; }
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    // Admins see everything, agents their assigned tickets, users the tickets they created
    public bool CanBeAccessedBy(Guid userId, string role) => role switch
    {
        Roles.Admin => true,
        Roles.Agent => AssignedToId == userId,
        _ => CreatedById == userId
    };
}
