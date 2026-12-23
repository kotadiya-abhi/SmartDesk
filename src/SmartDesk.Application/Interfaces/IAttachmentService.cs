using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface IAttachmentService
{
    Task<AttachmentResponse> UploadAsync(Guid ticketId, UploadFileRequest file, Guid userId, string role);
    Task<(byte[] FileBytes, string ContentType, string FileName)> DownloadAsync(Guid ticketId, Guid attachmentId, Guid userId, string role);
    Task<List<AttachmentResponse>> GetByTicketAsync(Guid ticketId, Guid userId, string role);
}
