using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Notifications.GetNotifications;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.Notifications;

[TestFixture]
[Category("Integration")]
public sealed class GetOrderNotificationsHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetOrderNotificationsHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetOrderNotificationsHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenRecipientHasUnreadNotifications_ReturnsOwnedUnreadNewestFirst()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);
        User otherRecipient = await OrderTestData.SeedBuyerAsync(_dbContext, "other@example.com");

        DateTimeOffset now = DateTimeOffset.UtcNow;

        OrderNotification older = await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                                              recipient.Id,
                                                                              OrderNotificationType.OrderItemConfirmed,
                                                                              orderId: 1,
                                                                              orderItemId: 1,
                                                                              now.AddHours(-2));

        OrderNotification newer = await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                                              recipient.Id,
                                                                              OrderNotificationType.OrderItemCancelled,
                                                                              orderId: 2,
                                                                              orderItemId: 2,
                                                                              now.AddHours(-1));

        await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                         recipient.Id,
                                                         OrderNotificationType.OrderItemsCreated,
                                                         orderId: 3,
                                                         orderItemId: 3,
                                                         now.AddHours(-3),
                                                         readAt: now);

        await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                         otherRecipient.Id,
                                                         OrderNotificationType.OrderItemConfirmed,
                                                         orderId: 4,
                                                         orderItemId: 4,
                                                         now);

        // Act
        IReadOnlyList<OrderNotificationResponse> result = await _sut.Handle(recipient.Id, CancellationToken.None);

        // Assert
        Assert.That(result.Select(notification => notification.Id), Is.EqualTo(new[] { newer.Id, older.Id }));
    }


    [Test]
    public async Task Handle_WhenRecipientHasNoUnreadNotifications_ReturnsEmpty()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);

        await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                         recipient.Id,
                                                         OrderNotificationType.OrderItemConfirmed,
                                                         orderId: 1,
                                                         orderItemId: 1,
                                                         DateTimeOffset.UtcNow,
                                                         readAt: DateTimeOffset.UtcNow);

        // Act
        IReadOnlyList<OrderNotificationResponse> result = await _sut.Handle(recipient.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Is.Empty);
    }
}