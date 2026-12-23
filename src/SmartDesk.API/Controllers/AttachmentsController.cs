using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;

namespace SmartDesk.API.Controllers;

[ApiController]
[Route("api/tickets/{ticketId}/attachments")]
[Authorize]
public class AttachmentsController : ControllerBase
{
    private readonly IAttachmentService _attachmentService;

    public AttachmentsController(IAttachmentService attachmentService)
    {
        _attachmentService = attachmentService;
    }

    // GET /api/tickets/{ticketId}/attachments
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid ticketId)
    {
        try
        {
            var result = await _attachmentService.GetByTicketAsync(ticketId, GetUserId(), GetRole());
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // POST /api/tickets/{ticketId}/attachments
    [HttpPost]
    public async Task<IActionResult> Upload(Guid ticketId, IFormFile file)
    {
        try
        {
            var uploadRequest = new UploadFileRequest
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                FileSize = file.Length,
                Content = file.OpenReadStream()
            };
            var result = await _attachmentService.UploadAsync(
                ticketId, uploadRequest, GetUserId(), GetRole());
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/tickets/{ticketId}/attachments/{attachmentId}/download
    [HttpGet("{attachmentId}/download")]
    public async Task<IActionResult> Download(Guid ticketId, Guid attachmentId)
    {
        try
        {
            var (fileBytes, contentType, fileName) =
                await _attachmentService.DownloadAsync(ticketId, attachmentId, GetUserId(), GetRole());
            return File(fileBytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string GetRole() =>
        User.FindFirstValue(ClaimTypes.Role)!;
}
