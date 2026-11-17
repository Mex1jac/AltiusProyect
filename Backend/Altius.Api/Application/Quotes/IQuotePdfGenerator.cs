using Altius.Api.Application.Quotes;

namespace Altius.Api.Application.Quotes;

/// <summary>Renders a quote version as a downloadable PDF document.</summary>
public interface IQuotePdfGenerator
{
    byte[] Generate(QuoteView quote);
}

public sealed record QuoteDocument(byte[] Content, string FileName);
