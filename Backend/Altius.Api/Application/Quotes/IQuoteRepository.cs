using Altius.Api.Domain.Quotes;

namespace Altius.Api.Application.Quotes;

public interface IQuoteRepository
{
    Task<QuoteView> CreateAsync(QuoteDraft draft, CancellationToken cancellationToken);
    Task<QuoteView> CreateRevisionAsync(long quoteId, QuoteDraft draft, CancellationToken cancellationToken);
    Task<QuoteView?> GetAsync(long quoteId, int? version, CancellationToken cancellationToken);

    Task<QuotePageView> ListAsync(
        QuoteStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<QuoteView?> UpdateDraftLinesAsync(
        long quoteId,
        int version,
        IReadOnlyList<UpdateQuoteLineRequest> lines,
        CancellationToken cancellationToken);

    Task<QuoteView?> TransitionAsync(
        long quoteId,
        int version,
        QuoteStatus nextStatus,
        string? note,
        CancellationToken cancellationToken);
}