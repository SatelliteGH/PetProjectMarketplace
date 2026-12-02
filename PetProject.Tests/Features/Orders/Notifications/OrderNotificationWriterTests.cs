using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.Notifications;

[TestFixture]
[Category("Integration")]
public sealed class OrderNotificationWriterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private OrderNotificationWriter _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new OrderNotificationWriter(_dbContext, new FixedTimeProvider(Now));
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task AddIfMissingAsync_WhenNotificationDoesNotExist_AddsItButDoesNotSave()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);

        // Act
        await _sut.AddIfMissingAsync(recipient.Id,
                                     OrderNotificationType.OrderItemConfirmed,
                                     orderId: 10,
                                     orderItemId: 20,
                                     CancellationToken.None);

        // Assert
        Assert.That(await CountAsync(), Is.Zero);

        await _dbContext.SaveChangesAsync();

        Assert.That(await CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task AddIfMissingAsync_WhenNotificationAlreadyExists_DoesNotAddDuplicate()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);

        await NotificationTestData.SeedNotificationAsync(_dbContext,
                                                         recipient.Id,
                                                         OrderNotificationType.OrderItemConfirmed,
                                                         orderId: 10,
                                                         orderItemId: 20,
                                                         Now.AddHours(-1));

        // Act
        await _sut.AddIfMissingAsync(recipient.Id,
                                     OrderNotificationType.OrderItemConfirmed,
                                     orderId: 10,
                                     orderItemId: 20,
                                     CancellationToken.None);

        await _dbContext.SaveChangesAsync();

        // Assert
        Assert.That(await CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task AddIfMissingAsync_WhenCalledTwiceBeforeSave_AddsSingleNotification()
    {
        // Arrange
        User recipient = await OrderTestData.SeedBuyerAsync(_dbContext);

        // Act
        await _sut.AddIfMissingAsync(recipient.Id,
                                     OrderNotificationType.OrderItemCancelled,
                                     orderId: 10,
                                     orderItemId: 20,
                                     CancellationToken.None);

        await _sut.AddIfMissingAsync(recipient.Id,
                                     OrderNotificationType.OrderItemCancelled,
                                     orderId: 10,
                                     orderItemId: 20,
                                     CancellationToken.None);

        await _dbContext.SaveChangesAsync();

        // Assert
        Assert.That(await CountAsync(), Is.EqualTo(1));
    }


    private async Task<int> CountAsync()
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.OrderNotifications.CountAsync();
    }


    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}