using PetProject.API.Common;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.ConfirmOrderItem;
using PetProject.API.Features.Orders.CreateOrder;
using PetProject.API.Features.Orders.GetOrder;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Features.Orders.GetSellerOrderItems;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Notifications.GetNotifications;
using PetProject.API.Features.Orders.Notifications.MarkNotificationRead;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.SellerCancelOrderItem;
using PetProject.API.Features.Orders.Services;

namespace PetProject.API.Features.Orders;

public static class OrdersModule
{
    public static IServiceCollection AddOrdersModule(this IServiceCollection services)
    {
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<GetOrdersHandler>();
        services.AddScoped<GetOrderHandler>();
        services.AddScoped<GetSellerOrderItemsHandler>();
        services.AddScoped<ConfirmOrderItemHandler>();
        services.AddScoped<CancelOrderItemHandler>();
        services.AddScoped<SellerCancelOrderItemHandler>();
        services.AddScoped<GetOrderNotificationsHandler>();
        services.AddScoped<MarkOrderNotificationReadHandler>();
        services.AddScoped<IOrderItemCancellationService, OrderItemCancellationService>();
        services.AddScoped<IOrderRealtimeNotifier, SignalROrderRealtimeNotifier>();
        services.AddScoped<IOrderNotificationWriter, OrderNotificationWriter>();

        return services;
    }


    public static IEndpointRouteBuilder MapOrdersModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateOrderEndpoint();
        app.MapGetOrdersEndpoint();
        app.MapGetOrderEndpoint();
        app.MapGetSellerOrderItemsEndpoint();
        app.MapConfirmOrderItemEndpoint();
        app.MapCancelOrderItemEndpoint();
        app.MapSellerCancelOrderItemEndpoint();
        app.MapGetNotificationsEndpoint();
        app.MapMarkNotificationReadEndpoint();
        app.MapHub<OrderHub>(ApiRoutes.OrderHub);

        return app;
    }
}
