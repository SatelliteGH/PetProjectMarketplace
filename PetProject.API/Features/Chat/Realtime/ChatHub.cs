using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PetProject.API.Features.Chat.Realtime;

[Authorize]
public sealed class ChatHub : Hub<IChatClient>;
