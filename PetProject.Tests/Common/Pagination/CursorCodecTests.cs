using PetProject.API.Common.Pagination;

namespace PetProject.Tests.Common.Pagination;

[TestFixture]
public sealed class CursorCodecTests
{
    [Test]
    public void Encode_ThenTryDecode_RoundTripsPayload()
    {
        // Arrange
        CursorPayload payload = new(new DateTimeOffset(2026, 12, 3, 10, 30, 0, TimeSpan.Zero), 42);
        string cursor = CursorCodec.Encode(payload);

        // Act
        bool decoded = CursorCodec.TryDecode(cursor, out CursorPayload? result);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(decoded, Is.True);
            Assert.That(result, Is.EqualTo(payload));
        });
    }


    [Test]
    public void TryDecode_WhenCursorIsNotBase64Url_ReturnsFalse()
    {
        Assert.That(CursorCodec.TryDecode<CursorPayload>("not a valid cursor!%%", out _), Is.False);
    }


    [Test]
    public void TryDecode_WhenJsonDoesNotMatchPayload_ReturnsFalse()
    {
        string cursor = CursorCodec.Encode("not a cursor payload");

        Assert.That(CursorCodec.TryDecode<CursorPayload>(cursor, out _), Is.False);
    }


    public sealed record CursorPayload(DateTimeOffset OrderDate, int OrderItemId);
}
