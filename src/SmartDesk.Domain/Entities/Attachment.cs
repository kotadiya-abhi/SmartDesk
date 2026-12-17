using SmartDesk.Domain.Common;

namespace SmartDesk.Domain.Entities;

public class Attachment : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;

    // Foreign keys
    public Guid TicketId { get; set; }
    public Guid UploadedById { get; set; }

    // Navigation properties
    public Ticket Ticket { get; set; } = null!;
    public User UploadedBy { get; set; } = null!;
}
