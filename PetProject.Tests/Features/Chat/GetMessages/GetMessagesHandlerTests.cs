using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Chat.GetMessages;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Chat.GetMessages;

[TestFixture]
[Category("Integration")]
public sealed class GetMessagesHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetMessagesHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetMessagesHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenUserIsBuyer_ReturnsConversationMessages()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        Guid clientMessageId = Guid.NewGuid();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        await SeedMessageAsync(conversation, buyer, "first", now.AddMinutes(-1), clientMessageId);
        await SeedMessageAsync(conversation, seller, "second", now);

        User otherSeller = await OrderTestData.SeedSellerAsync(_dbContext, "other-seller@example.com");
        Conversation otherConversation = await SeedConversationAsync(buyer, otherSeller);
        await SeedMessageAsync(otherConversation, buyer, "foreign message", now);

        // Act
        CursorPage<ChatMessageResponse> page =
            await _sut.Handle(buyer.Id, conversation.Id, new GetMessagesRequest(), CancellationToken.None);

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(page.Items[0].Body, Is.EqualTo("second"));
            Assert.That(page.Items[0].SenderId, Is.EqualTo(seller.Id));
            Assert.That(page.Items[1].Body, Is.EqualTo("first"));
            Assert.That(page.Items[1].SenderId, Is.EqualTo(buyer.Id));
            Assert.That(page.Items[1].ClientMessageId, Is.EqualTo(clientMessageId));
            Assert.That(page.HasMore, Is.False);
            Assert.That(page.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenUserIsSeller_ReturnsConversationMessages()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        await SeedMessageAsync(conversation, buyer, "hello", DateTimeOffset.UtcNow);

        // Act
        CursorPage<ChatMessageResponse> page =
            await _sut.Handle(seller.Id, conversation.Id, new GetMessagesRequest(), CancellationToken.None);

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.That(page.Items[0].SenderId, Is.EqualTo(buyer.Id));
    }


    [Test]
    public async Task Handle_WhenConversationHasNoMessages_ReturnsEmptyPage()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        // Act
        CursorPage<ChatMessageResponse> page =
            await _sut.Handle(buyer.Id, conversation.Id, new GetMessagesRequest(), CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(page.Items, Is.Empty);
            Assert.That(page.HasMore, Is.False);
            Assert.That(page.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenUserIsNotParticipant_ThrowsConversationNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        await SeedMessageAsync(conversation, buyer, "secret", DateTimeOffset.UtcNow);

        User anotherBuyer = await OrderTestData.SeedBuyerAsync(_dbContext, "another-buyer@example.com");
        User anotherSeller = await OrderTestData.SeedSellerAsync(_dbContext, "another-seller@example.com");
        await SeedConversationAsync(anotherBuyer, anotherSeller);

        // Act
        Func<Task> act = () => _sut.Handle(anotherBuyer.Id,
                                           conversation.Id,
                                           new GetMessagesRequest(),
                                           CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ConversationNotFoundException>(act);
    }


    [Test]
    public async Task Handle_WhenConversationDoesNotExist_ThrowsConversationNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        await SeedConversationAsync(buyer, seller);

        // Act
        Func<Task> act = () => _sut.Handle(buyer.Id, 999_999, new GetMessagesRequest(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ConversationNotFoundException>(act);
    }


    [Test]
    public async Task Handle_WhenCursorIsMalformed_ThrowsInvalidCursorException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);
        await SeedMessageAsync(conversation, buyer, "message", DateTimeOffset.UtcNow);

        GetMessagesRequest request = new("!!!");

        // Act
        Func<Task> act = () => _sut.Handle(buyer.Id, conversation.Id, request, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidCursorException>(act);
    }


    [Test]
    public async Task Handle_WhenMessagesShareCreatedAt_OrdersByGreaterIdFirst()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        DateTimeOffset sameMoment = DateTimeOffset.UtcNow;
        ChatMessage earlier = await SeedMessageAsync(conversation, buyer, "earlier id", sameMoment);
        ChatMessage greater = await SeedMessageAsync(conversation, seller, "greater id", sameMoment);

        // Act
        CursorPage<ChatMessageResponse> page =
            await _sut.Handle(buyer.Id, conversation.Id, new GetMessagesRequest(), CancellationToken.None);

        // Assert
        Assert.That(page.Items.Select(item => item.Id),
                      Is.EqualTo(new[] { greater.Id, earlier.Id }));
    }


    [Test]
    public async Task Handle_WhenPagingThroughMessagesWithSharedCreatedAt_ReturnsEachMessageOnce()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        ChatMessage oldest = await SeedMessageAsync(conversation, buyer, "oldest", now.AddMinutes(-2));
        ChatMessage middle = await SeedMessageAsync(conversation, buyer, "middle", now.AddMinutes(-1));
        ChatMessage newest = await SeedMessageAsync(conversation, seller, "newest", now.AddMinutes(-1));

        List<ChatMessageResponse> collected = [];
        string? cursor = null;

        // Act
        while (true)
        {
            CursorPage<ChatMessageResponse> page =
                await _sut.Handle(buyer.Id,
                                  conversation.Id,
                                  new GetMessagesRequest(cursor, Limit: 1),
                                  CancellationToken.None);

            collected.AddRange(page.Items);
            cursor = page.NextCursor;

            if (!page.HasMore)
                break;
        }

        // Assert
        Assert.That(collected.Select(item => item.Id),
                      Is.EqualTo(new[] { newest.Id, middle.Id, oldest.Id }));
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


    private async Task<ChatMessage> SeedMessageAsync(Conversation conversation,
                                                     User sender,
                                                     string body,
                                                     DateTimeOffset createdAt,
                                                     Guid? clientMessageId = null)
    {
        ChatMessage message = new()
        {
            ConversationId = conversation.Id,
            SenderId = sender.Id,
            Body = body,
            CreatedAt = createdAt,
            ClientMessageId = clientMessageId
        };

        _dbContext.ChatMessages.Add(message);
        await _dbContext.SaveChangesAsync();

        return message;
    }
}
