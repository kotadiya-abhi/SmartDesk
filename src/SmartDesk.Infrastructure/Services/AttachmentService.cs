using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Entities;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class AttachmentService : IAttachmentService
{
    private readonly AppDbContext _db;
    private readonly string _uploadFolder;

    // Allowed file types for security
    private static readonly string[] AllowedTypes =
        ["image/png", "image/jpeg", "image/gif", "application/pdf",
         "text/plain", "application/msword",
         "application/vnd.openxmlformats-officedocument.wordprocessingml.document"];

    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    public AttachmentService(AppDbContext db)
    {
        _db = db;
        _uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        Directory.CreateDirectory(_uploadFolder);
    }

    public async Task<AttachmentResponse> UploadAsync(
        Guid ticketId, UploadFileRequest file, Guid userId, string role)
    {
        await EnsureAccessAsync(ticketId, userId, role);

        // Validate file size
        if (file.FileSize > MaxFileSizeBytes)
            throw new Exception("File size cannot exceed 10 MB.");

        // Validate file type
        if (!AllowedTypes.Contains(file.ContentType))
            throw new Exception("File type not allowed.");

        // Save file to disk with unique name
        var fileName = Path.GetFileName(file.FileName);
        var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
        var filePath = Path.Combine(_uploadFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
            await file.Content.CopyToAsync(stream);

        // Save record to database
        var attachment = new Attachment
        {
            FileName = fileName,
            FilePath = filePath,
            FileSize = file.FileSize,
            ContentType = file.ContentType,
            TicketId = ticketId,
            UploadedById = userId
        };

        _db.Attachments.Add(attachment);
        await _db.SaveChangesAsync();

        var user = await _db.Users.FindAsync(userId);

        return new AttachmentResponse
        {
            Id = attachment.Id,
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            FileSize = attachment.FileSize,
            UploadedBy = user?.FullName ?? string.Empty,
            CreatedAt = attachment.CreatedAt
        };
    }

    public async Task<(byte[] FileBytes, string ContentType, string FileName)> DownloadAsync(
        Guid ticketId, Guid attachmentId, Guid userId, string role)
    {
        await EnsureAccessAsync(ticketId, userId, role);

        var attachment = await _db.Attachments
            .FirstOrDefaultAsync(a => a.Id == attachmentId && a.TicketId == ticketId)
            ?? throw new Exception("Attachment not found.");

        if (!File.Exists(attachment.FilePath))
            throw new Exception("File no longer exists on server.");

        var fileBytes = await File.ReadAllBytesAsync(attachment.FilePath);
        return (fileBytes, attachment.ContentType, attachment.FileName);
    }

    public async Task<List<AttachmentResponse>> GetByTicketAsync(
        Guid ticketId, Guid userId, string role)
    {
        await EnsureAccessAsync(ticketId, userId, role);

        return await _db.Attachments
            .Include(a => a.UploadedBy)
            .Where(a => a.TicketId == ticketId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AttachmentResponse
            {
                Id = a.Id,
                FileName = a.FileName,
                ContentType = a.ContentType,
                FileSize = a.FileSize,
                UploadedBy = a.UploadedBy.FullName,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();
    }

    private async Task EnsureAccessAsync(Guid ticketId, Guid userId, string role)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId)
            ?? throw new Exception("Ticket not found.");

        if (!ticket.CanBeAccessedBy(userId, role))
            throw new Exception("Access denied.");
    }
}
