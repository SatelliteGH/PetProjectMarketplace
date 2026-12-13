using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Chat.GetConversations;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Chat.GetConversations;

[TestFixture]
[Category("Integration")]
public sealed class GetConversationsHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetConversationsHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetConversationsHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenUserIsBuyer_ReturnsSellerStoreName()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(conversation.Id));
            Assert.That(result[0].OtherPartyId, Is.EqualTo(seller.Id));
            Assert.That(result[0].OtherPartyName, Is.EqualTo(seller.SellerProfile!.StoreName));
            Assert.That(result[0].IsBuyer, Is.True);
        });
    }


    [Test]
    public async Task Handle_WhenUserIsSeller_ReturnsBuyerDisplayName()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(seller.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(conversation.Id));
            Assert.That(result[0].OtherPartyId, Is.EqualTo(buyer.Id));
            Assert.That(result[0].OtherPartyName, Is.EqualTo(buyer.DisplayName));
            Assert.That(result[0].IsBuyer, Is.False);
        });
    }


    [Test]
    public async Task Handle_WhenConversationHasNoMessages_ReturnsEmptyPreview()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].LastMessageBody, Is.Null);
            Assert.That(result[0].LastMessageSenderId, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenConversationHasMessages_ReturnsLatestMessage()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        await SeedMessageAsync(conversation, buyer, "first", now.AddMinutes(-2));
        await SeedMessageAsync(conversation, seller, "second", now.AddMinutes(-1));

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].LastMessageBody, Is.EqualTo("second"));
            Assert.That(result[0].LastMessageSenderId, Is.EqualTo(seller.Id));
        });
    }


    [Test]
    public async Task Handle_WhenMessagesShareCreatedAt_ReturnsMessageWithGreaterId()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Conversation conversation = await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        DateTimeOffset sameMoment = DateTimeOffset.UtcNow;
        await SeedMessageAsync(conversation, buyer, "earlier id", sameMoment);
        await SeedMessageAsync(conversation, seller, "greater id", sameMoment);

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result[0].LastMessageBody, Is.EqualTo("greater id"));
            Assert.That(result[0].LastMessageSenderId, Is.EqualTo(seller.Id));
        });
    }


    [Test]
    public async Task Handle_WhenUserHasSeveralConversations_OrdersByLastMessageAtThenIdDescending()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User firstSeller = await OrderTestData.SeedSellerAsync(_dbContext, "first@example.com");
        User secondSeller = await OrderTestData.SeedSellerAsync(_dbContext, "second@example.com");
        User thirdSeller = await OrderTestData.SeedSellerAsync(_dbContext, "third@example.com");

        DateTimeOffset sameMoment = DateTimeOffset.UtcNow;
        Conversation first = await SeedConversationAsync(buyer, firstSeller, sameMoment);
        Conversation second = await SeedConversationAsync(buyer, secondSeller, sameMoment);
        Conversation third = await SeedConversationAsync(buyer, thirdSeller, sameMoment.AddHours(1));

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result.Select(item => item.Id),
                      Is.EqualTo(new[] { third.Id, second.Id, first.Id }));
    }


    [Test]
    public async Task Handle_WhenUserIsNotParticipant_ReturnsEmptyList()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        User stranger = await OrderTestData.SeedBuyerAsync(_dbContext, "stranger@example.com");
        await SeedConversationAsync(buyer, seller, DateTimeOffset.UtcNow);

        // Act
        IReadOnlyList<ConversationListItemResponse> result =
            await _sut.Handle(stranger.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Is.Empty);
    }


    private async Task<Conversation> SeedConversationAsync(User buyer,
                                                           User seller,
                                                           DateTimeOffset lastMessageAt)
    {
        Conversation conversation = new()
        {
            BuyerId = buyer.Id,
            SellerProfileId = seller.Id,
            CreatedAt = lastMessageAt.AddMinutes(-5),
            LastMessageAt = lastMessageAt
        };

        _dbContext.Conversations.Add(conversation);
        await _dbContext.SaveChangesAsync();

        return conversation;
    }


    private async Task SeedMessageAsync(Conversation conversation,
                                        User sender,
                                        string body,
                                        DateTimeOffset createdAt)
    {
        _dbContext.ChatMessages.Add(new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = sender.Id,
            Body = body,
            CreatedAt = createdAt
        });
        await _dbContext.SaveChangesAsync();
    }
}
