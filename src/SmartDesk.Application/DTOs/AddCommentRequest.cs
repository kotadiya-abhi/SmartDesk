namespace SmartDesk.Application.DTOs;

public class AddCommentRequest
{
    public string Message { get; set; } = string.Empty;
    public bool IsInternal { get; set; } = false;
}
