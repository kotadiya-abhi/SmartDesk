using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface ITicketService
{
    Task<PagedResult<TicketResponse>> GetAllAsync(TicketListRequest request, Guid userId, string role);
    Task<TicketResponse> GetByIdAsync(Guid id, Guid userId, string role);
    Task<TicketResponse> CreateAsync(CreateTicketRequest request, Guid createdById);
    Task<TicketResponse> UpdateStatusAsync(Guid id, UpdateTicketStatusRequest request, Guid userId, string role);
    Task<TicketResponse> AssignAsync(Guid ticketId, Guid agentId);
}
