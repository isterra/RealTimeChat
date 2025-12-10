using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ChatApi.Data;
using ChatApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatApi.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize] 
public class MessagesController : ControllerBase
{
    private readonly ChatDbContext _dbContext;

    public MessagesController(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET /messages/{otherUserId}
    [HttpGet("{otherUserId:int}")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetConversationWithUser(int otherUserId)
    {
        var currentUserId = GetCurrentUserId();

        if (currentUserId == null)
        {
            return Unauthorized(new { message = "Invalid or missing user id in token." });
        }

        var userId = currentUserId.Value;

        var messages = await _dbContext.Messages
            .Where(m =>
                (m.SenderId == userId && m.ReceiverId == otherUserId) ||
                (m.SenderId == otherUserId && m.ReceiverId == userId))
            .OrderBy(m => m.CreatedAt)
            .Select(m => new MessageDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                ReceiverId = m.ReceiverId,
                Text = m.Text,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();

        return Ok(messages);
    }

    private int? GetCurrentUserId()
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!string.IsNullOrEmpty(sub) && int.TryParse(sub, out var idFromSub))
        {
            return idFromSub;
        }

        var nameId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(nameId) && int.TryParse(nameId, out var idFromName))
        {
            return idFromName;
        }

        return null;
    }
}
