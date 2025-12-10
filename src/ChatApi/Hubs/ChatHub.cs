using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;

namespace ChatApi.Hubs;

[Authorize] 
public class ChatHub : Hub
{
    // Quando conecta, adiciona a conexão ao grupo do próprio userId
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

    // Chamado pelo cliente para enviar mensagem
    public async Task SendMessage(string targetUserId, string text)
    {
        var senderId = GetUserId();

        if (string.IsNullOrWhiteSpace(senderId) || string.IsNullOrWhiteSpace(text))
        {
            return; // nada pra fazer
        }

        var message = new
        {
            senderId,
            targetUserId,
            text,
            sentAt = DateTime.UtcNow
        };

        // Envia para o remetente
        await Clients.Group(senderId).SendAsync("ReceiveMessage", message);

        // Se o destinatário for outro usuário, envia pra ele também
        if (targetUserId != senderId)
        {
            await Clients.Group(targetUserId).SendAsync("ReceiveMessage", message);
        }

        // Na próxima etapa vamos salvar isso no banco (SQL Server)
    }

    private string? GetUserId()
    {
        // No AuthApi, usamos o sub como userId
        var sub = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!string.IsNullOrEmpty(sub))
        {
            return sub;
        }

        // Fallback
        return Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
