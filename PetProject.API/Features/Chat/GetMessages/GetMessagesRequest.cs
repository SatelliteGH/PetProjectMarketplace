using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Chat.GetMessages;

public sealed record GetMessagesRequest(string? Cursor = null,
                                        int Limit = CursorPagination.DefaultLimit);
