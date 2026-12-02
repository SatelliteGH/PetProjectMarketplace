using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.Notifications.MarkNotificationRead;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.Notifications;

[TestFixture]
[Category("Integration")]
public sealed class MarkOrderNotificationReadHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private MarkOrderNotificationReadHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new MarkOrderNotificationReadHandler(_dbContext, new FixedTimeProvider(Now));
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenNotificationBelongsToRecipient_MarksItRead()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);
        OrderNotification notification = await SeedNotificationAsync(recipient.Id);

        // Act
        await _sut.Handle(notification.Id, recipient.Id, CancellationToken.None);

        // Assert
        Assert.That(await GetReadAtAsync(notification.Id), Is.EqualTo(Now));
    }


    [Test]
    public async Task Handle_WhenNotificationIsAlreadyRead_KeepsOriginalReadAt()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);
        DateTimeOffset originalReadAt = Now.AddDays(-1);
        OrderNotification notification = await SeedNotificationAsync(recipient.Id, originalReadAt);

        // Act
        await _sut.Handle(notification.Id, recipient.Id, CancellationToken.None);

        // Assert
        Assert.That(await GetReadAtAsync(notification.Id), Is.EqualTo(originalReadAt));
    }


    [Test]
    public async Task Handle_WhenNotificationBelongsToAnotherRecipient_ThrowsNotificationNotFoundException()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);
        User otherRecipient = await OrderTestData.SeedBuyerAsync(_dbContext, "other@example.com");
        OrderNotification notification = await SeedNotificationAsync(otherRecipient.Id);

        // Act & Assert
        await Assert.ThrowsAsync<NotificationNotFoundException>(() => _sut.Handle(notification.Id,
                                                                                  recipient.Id,
                                                                                  CancellationToken.None));

        Assert.That(await GetReadAtAsync(notification.Id), Is.Null);
    }


    [Test]
    public async Task Handle_WhenNotificationDoesNotExist_ThrowsNotificationNotFoundException()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);

        // Act & Assert
        await Assert.ThrowsAsync<NotificationNotFoundException>(() => _sut.Handle(999,
                                                                                  recipient.Id,
                                                                                  CancellationToken.None));
    }


    private Task<OrderNotification> SeedNotificationAsync(int recipientId, DateTimeOffset? readAt = null)
    {
        return NotificationTestData.SeedNotificationAsync(_dbContext,
                                                          recipientId,
                                                          OrderNotificationType.OrderItemConfirmed,
                                                          orderId: 1,
                                                          orderItemId: 1,
                                                          Now.AddDays(-2),
                                                          readAt);
    }


    private async Task<DateTimeOffset?> GetReadAtAsync(int notificationId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.OrderNotifications
                              .AsNoTracking()
                              .Where(notification => notification.Id == notificationId)
                              .Select(notification => notification.ReadAt)
                              .SingleAsync();
    }


    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}