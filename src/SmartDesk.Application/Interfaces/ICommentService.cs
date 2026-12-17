using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface ICommentService
{
    Task<CommentResponse> AddAsync(Guid ticketId, AddCommentRequest request, Guid userId, string role);
}
