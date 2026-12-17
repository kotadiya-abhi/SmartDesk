using SmartDesk.Domain.Enums;

namespace SmartDesk.Application.DTOs;

public class UpdateTicketStatusRequest
{
    public TicketStatus Status { get; set; }
}
