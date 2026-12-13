using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Chat.GetMessages;
using PetProject.API.Features.Chat.Realtime;
using PetProject.API.Features.Chat.SendMessage;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Chat.SendMessage;

[TestFixture]
[Category("Integration")]
public sealed class SendMessageHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private IChatRealtimeNotifier _notifier = null!;
    private SendMessageHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IChatRealtimeNotifier>();
        _sut = new SendMessageHandler(_dbContext,
                                      TimeProvider.System,
                                      _notifier,
                                      NullLogger<SendMessageHandler>.Instance);
    }


    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenMessageIsNew_PersistsTrimmedMessageAndUpdatesLastMessageAt()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        SendMessageRequest request = new("  hello  ", clientMessageId);

        // Act
        SendMessageResult result = await _sut.Handle(buyer.Id, conversation.Id, request, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsNew, Is.True);
            Assert.That(result.Message.Id, Is.GreaterThan(0));
            Assert.That(result.Message.SenderId, Is.EqualTo(buyer.Id));
            Assert.That(result.Message.Body, Is.EqualTo("hello"));
            Assert.That(result.Message.ClientMessageId, Is.EqualTo(clientMessageId));
        });

        await using AppDbContext assertContext = _database.CreateContext();
        ChatMessage savedMessage = await assertContext.ChatMessages.SingleAsync();
        Conversation updatedConversation = await assertContext.Conversations.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(savedMessage.Id, Is.EqualTo(result.Message.Id));
            Assert.That(savedMessage.ClientMessageId, Is.EqualTo(clientMessageId));
            Assert.That(updatedConversation.LastMessageAt, Is.EqualTo(savedMessage.CreatedAt));
        });
    }


    [Test]
    public async Task Handle_WhenClientMessageIdRepeats_ReturnsStoredMessage()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        SendMessageResult first =
            await _sut.Handle(buyer.Id, conversation.Id, new SendMessageRequest("hello", clientMessageId), CancellationToken.None);

        // Act
        SendMessageResult second =
            await _sut.Handle(buyer.Id, conversation.Id, new SendMessageRequest("hello", clientMessageId), CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.IsNew, Is.False);
            Assert.That(second.Message.Id, Is.EqualTo(first.Message.Id));
            Assert.That(second.Message.Body, Is.EqualTo("hello"));
        });

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenClientMessageIdRepeatsWithDifferentBody_ThrowsIdempotencyConflictException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        await _sut.Handle(buyer.Id,
                          conversation.Id,
                          new SendMessageRequest("hello", clientMessageId),
                          CancellationToken.None);

        // Act
        Func<Task> act = () => _sut.Handle(buyer.Id,
                                           conversation.Id,
                                           new SendMessageRequest("different", clientMessageId),
                                           CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ChatMessageIdempotencyConflictException>(act);

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenConcurrentRequestsShareClientMessageIdWithDifferentBodies_ThrowsIdempotencyConflictException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        await using AppDbContext firstContext = _database.CreateContext();
        await using AppDbContext secondContext = _database.CreateContext();

        AsyncBarrier barrier = new(participantCount: 2);

        SendMessageHandler firstHandler = new(firstContext,
                                              new BarrierTimeProvider(barrier),
                                              Substitute.For<IChatRealtimeNotifier>(),
                                              NullLogger<SendMessageHandler>.Instance);
        SendMessageHandler secondHandler = new(secondContext,
                                               new BarrierTimeProvider(barrier),
                                               Substitute.For<IChatRealtimeNotifier>(),
                                               NullLogger<SendMessageHandler>.Instance);

        // Act
        Func<Task> act = () => Task.WhenAll(
                                              firstHandler.Handle(buyer.Id,
                                                                  conversation.Id,
                                                                  new SendMessageRequest("first", clientMessageId),
                                                                  CancellationToken.None),
                                              secondHandler.Handle(buyer.Id,
                                                                   conversation.Id,
                                                                   new SendMessageRequest("second", clientMessageId),
                                                                   CancellationToken.None));

        // Assert
        await Assert.ThrowsAsync<ChatMessageIdempotencyConflictException>(act);

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenClientMessageIdIsNull_CreatesNewMessageOnEveryCall()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        // Act
        SendMessageResult first =
            await _sut.Handle(buyer.Id, conversation.Id, new SendMessageRequest("hello"), CancellationToken.None);
        SendMessageResult second =
            await _sut.Handle(buyer.Id, conversation.Id, new SendMessageRequest("hello"), CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsNew, Is.True);
            Assert.That(second.IsNew, Is.True);
            Assert.That(second.Message.Id, Is.Not.EqualTo(first.Message.Id));
            Assert.That(first.Message.ClientMessageId, Is.Null);
        });

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(2));
    }


    [Test]
    public async Task Handle_WhenUserIsNotParticipant_ThrowsConversationNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        User anotherBuyer = await OrderTestData.SeedBuyerAsync(_dbContext, "another-buyer@example.com");
        User anotherSeller = await OrderTestData.SeedSellerAsync(_dbContext, "another-seller@example.com");
        await SeedConversationAsync(anotherBuyer, anotherSeller);

        // Act
        Func<Task> act = () => _sut.Handle(anotherBuyer.Id,
                                           conversation.Id,
                                           new SendMessageRequest("intruder"),
                                           CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ConversationNotFoundException>(act);
        Assert.That(await _dbContext.ChatMessages.CountAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenConcurrentRequestsShareClientMessageId_CreatesSingleMessage()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        await using AppDbContext firstContext = _database.CreateContext();
        await using AppDbContext secondContext = _database.CreateContext();

        AsyncBarrier barrier = new(participantCount: 2);

        SendMessageHandler firstHandler = new(firstContext,
                                              new BarrierTimeProvider(barrier),
                                              Substitute.For<IChatRealtimeNotifier>(),
                                              NullLogger<SendMessageHandler>.Instance);
        SendMessageHandler secondHandler = new(secondContext,
                                               new BarrierTimeProvider(barrier),
                                               Substitute.For<IChatRealtimeNotifier>(),
                                               NullLogger<SendMessageHandler>.Instance);

        SendMessageRequest request = new("hello", clientMessageId);

        // Act
        SendMessageResult[] results = await Task.WhenAll(
                                                       firstHandler.Handle(buyer.Id, conversation.Id, request, CancellationToken.None),
                                                       secondHandler.Handle(buyer.Id, conversation.Id, request, CancellationToken.None));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(results.Count(result => result.IsNew), Is.EqualTo(1));
            Assert.That(results.Select(result => result.Message.Id).Distinct(), Has.Exactly(1).Items);
        });

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenMessageIsNew_NotifiesBothParticipants()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        Guid clientMessageId = Guid.NewGuid();

        // Act
        SendMessageResult result = await _sut.Handle(buyer.Id,
                                                     conversation.Id,
                                                     new SendMessageRequest("hello", clientMessageId),
                                                     CancellationToken.None);

        // Assert
        await _notifier.Received(1)
                       .NotifyConversationMessageAsync(
                           Arg.Is<IReadOnlyCollection<int>>(participantIds => participantIds.Count == 2 &&
                                                                              participantIds.Contains(buyer.Id) &&
                                                                              participantIds.Contains(seller.Id)),
                           conversation.Id,
                           Arg.Is<ChatMessageResponse>(message => message.Id == result.Message.Id &&
                                                                  message.SenderId == buyer.Id &&
                                                                  message.Body == "hello" &&
                                                                  message.ClientMessageId == clientMessageId));
    }


    [Test]
    public async Task Handle_WhenNotificationFails_StillPersistsMessage()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        _notifier.NotifyConversationMessageAsync(Arg.Any<IReadOnlyCollection<int>>(),
                                                 Arg.Any<int>(),
                                                 Arg.Any<ChatMessageResponse>())
                 .Returns(Task.FromException(new InvalidOperationException("SignalR is unavailable")));

        // Act
        SendMessageResult result = await _sut.Handle(buyer.Id,
                                                     conversation.Id,
                                                     new SendMessageRequest("hello"),
                                                     CancellationToken.None);

        // Assert
        Assert.That(result.IsNew, Is.True);

        await using AppDbContext assertContext = _database.CreateContext();
        Assert.That(await assertContext.ChatMessages.CountAsync(), Is.EqualTo(1));
    }


    [Test]
    public async Task Handle_WhenClientMessageIdIsReplayed_DoesNotNotifyAgain()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        SendMessageRequest request = new("hello", Guid.NewGuid());

        await _sut.Handle(buyer.Id, conversation.Id, request, CancellationToken.None);

        // Act
        SendMessageResult replay = await _sut.Handle(buyer.Id, conversation.Id, request, CancellationToken.None);

        // Assert
        Assert.That(replay.IsNew, Is.False);

        await _notifier.Received(1)
                       .NotifyConversationMessageAsync(Arg.Any<IReadOnlyCollection<int>>(),
                                                       Arg.Any<int>(),
                                                       Arg.Any<ChatMessageResponse>());
    }


    private async Task<Conversation> SeedConversationAsync(User buyer, User seller)
    {
        Conversation conversation = new()
        {
            BuyerId = buyer.Id,
            SellerProfileId = seller.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            LastMessageAt = DateTimeOffset.UtcNow
        };

        _dbContext.Conversations.Add(conversation);
        await _dbContext.SaveChangesAsync();

        return conversation;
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
