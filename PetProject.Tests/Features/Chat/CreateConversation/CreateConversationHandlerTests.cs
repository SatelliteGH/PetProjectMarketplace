using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Chat.CreateConversation;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Chat.CreateConversation;

[TestFixture]
[Category("Integration")]
public sealed class CreateConversationHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private CreateConversationHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new CreateConversationHandler(_dbContext, TimeProvider.System);
    }


    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenConversationDoesNotExist_CreatesConversation()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        CreateConversationRequest request = new(seller.Id);

        // Act
        CreateConversationResult result = await _sut.Handle(buyer.Id, request, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsNew, Is.True);
            Assert.That(result.Conversation.Id, Is.GreaterThan(0));
            Assert.That(result.Conversation.BuyerId, Is.EqualTo(buyer.Id));
            Assert.That(result.Conversation.SellerProfileId, Is.EqualTo(seller.Id));
            Assert.That(result.Conversation.CreatedAt, Is.EqualTo(result.Conversation.LastMessageAt));
        });

        await using AppDbContext assertContext = _database.CreateContext();
        Conversation conversation = await assertContext.Conversations.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(conversation.Id, Is.EqualTo(result.Conversation.Id));
            Assert.That(conversation.BuyerId, Is.EqualTo(buyer.Id));
            Assert.That(conversation.SellerProfileId, Is.EqualTo(seller.Id));
        });
    }


    [Test]
    public async Task Handle_WhenConversationExists_ReturnsExistingWithoutDuplicate()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        CreateConversationRequest request = new(seller.Id);

        // Act
        CreateConversationResult first = await _sut.Handle(buyer.Id, request, CancellationToken.None);
        CreateConversationResult second = await _sut.Handle(buyer.Id, request, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsNew, Is.True);
            Assert.That(second.IsNew, Is.False);
            Assert.That(second.Conversation.Id, Is.EqualTo(first.Conversation.Id));
        });

        Assert.That(await _dbContext.Conversations.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenSellerIsBuyer_ThrowsSelfConversationNotAllowedException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        CreateConversationRequest request = new(buyer.Id);

        // Act
        Func<Task> act = () => _sut.Handle(buyer.Id, request, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<SelfConversationNotAllowedException>(act);
        Assert.That(await _dbContext.Conversations.CountAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenSellerProfileDoesNotExist_ThrowsChatSellerNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        CreateConversationRequest request = new(999_999);

        // Act
        Func<Task> act = () => _sut.Handle(buyer.Id, request, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ChatSellerNotFoundException>(act);
        Assert.That(await _dbContext.Conversations.CountAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenTwoRequestsCreateSameConversationConcurrently_CreatesSingleConversation()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);

        await using AppDbContext firstContext = _database.CreateContext();
        await using AppDbContext secondContext = _database.CreateContext();

        AsyncBarrier barrier = new(participantCount: 2);

        CreateConversationHandler firstHandler = new(firstContext, new BarrierTimeProvider(barrier));
        CreateConversationHandler secondHandler = new(secondContext, new BarrierTimeProvider(barrier));

        CreateConversationRequest request = new(seller.Id);

        // Act
        CreateConversationResult[] results = await Task.WhenAll(
                                                         firstHandler.Handle(buyer.Id, request, CancellationToken.None),
                                                         secondHandler.Handle(buyer.Id, request, CancellationToken.None));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(results.Count(result => result.IsNew), Is.EqualTo(1));
            Assert.That(results.Select(result => result.Conversation.Id).Distinct(), Has.Exactly(1).Items);
        });

        Assert.That(await _dbContext.Conversations.CountAsync(), Is.EqualTo(1));
    }


    private sealed class BarrierTimeProvider(AsyncBarrier barrier) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            barrier.SignalAndWaitAsync(CancellationToken.None).GetAwaiter().GetResult();

            return DateTimeOffset.UtcNow;
        }
    }
}