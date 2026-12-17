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
        var result = await _attachmentService.GetByTicketAsync(ticketId);
        return Ok(result);
    }

    // POST /api/tickets/{ticketId}/attachments
    [HttpPost]
    public async Task<IActionResult> Upload(Guid ticketId, IFormFile file)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var uploadRequest = new UploadFileRequest
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                FileSize = file.Length,
                Content = file.OpenReadStream()
            };
            var result = await _attachmentService.UploadAsync(ticketId, uploadRequest, userId);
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
                await _attachmentService.DownloadAsync(attachmentId);
            return File(fileBytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
