using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface IAttachmentService
{
    Task<AttachmentResponse> UploadAsync(Guid ticketId, UploadFileRequest file, Guid uploadedById);
    Task<(byte[] FileBytes, string ContentType, string FileName)> DownloadAsync(Guid attachmentId);
    Task<List<AttachmentResponse>> GetByTicketAsync(Guid ticketId);
}
