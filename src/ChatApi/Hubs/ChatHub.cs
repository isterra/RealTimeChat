using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ChatApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatApi.Hubs;

[Authorize] 
public class ChatHub : Hub
{
    private readonly ChatDbContext _dbContext;

    public ChatHub(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();

        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, userId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();

        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessage(string targetUserId, string text)
    {
        var senderIdStr = GetUserId();

        if (string.IsNullOrWhiteSpace(senderIdStr) ||
            string.IsNullOrWhiteSpace(targetUserId) ||
            string.IsNullOrWhiteSpace(text))
        {
            return; 
        }

 
        if (!int.TryParse(senderIdStr, out var senderId))
        {
            return;
        }

        if (!int.TryParse(targetUserId, out var receiverId))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var entity = new Message
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Text = text,
            CreatedAt = now
        };

        await _dbContext.Messages.AddAsync(entity);
        await _dbContext.SaveChangesAsync();

        var messageDto = new
        {
            id = entity.Id,
            senderId = entity.SenderId,
            targetUserId = entity.ReceiverId,
            text = entity.Text,
            sentAt = entity.CreatedAt
        };


        await Clients.Group(senderIdStr).SendAsync("ReceiveMessage", messageDto);

        if (targetUserId != senderIdStr)
        {
            await Clients.Group(targetUserId).SendAsync("ReceiveMessage", messageDto);
        }
    }

    private string? GetUserId()
    {
        var sub = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!string.IsNullOrEmpty(sub))
        {
            return sub;
        }
        return Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
