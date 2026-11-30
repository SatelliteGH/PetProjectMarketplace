using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PetProject.API.Features.Orders.Realtime;

[Authorize]
public sealed class OrderHub : Hub<IOrderClient>;
