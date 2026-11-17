using Altius.Api.Application.Common;
using Altius.Api.Application.Quotes;
using Altius.Api.Domain.Quotes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Altius.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public sealed class QuotesController(QuoteService service) : ControllerBase
{
    [HttpPost("requests")]
    [EnableRateLimiting("publicQuoteRequests")]
    public async Task<IActionResult> CreatePublicRequest(
        CreatePublicQuoteRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var quote = await service.CreatePublicRequestAsync(request, cancellationToken);
            return StatusCode(
                StatusCodes.Status201Created,
                new PublicQuoteRequestAccepted(quote.Number));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
    }

    [HttpPost]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> Create(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created,
                await service.CreateAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
    }

    [HttpGet]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.ListAsync(status, search, page, pageSize, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{quoteId:long}")]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> Get(
        long quoteId,
        [FromQuery] int? version,
        CancellationToken cancellationToken)
    {
        var quote = await service.GetAsync(quoteId, version, cancellationToken);
        return quote is null ? NotFound() : Ok(quote);
    }

    [HttpPut("{quoteId:long}/versions/{version:int}/lines")]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> UpdateLines(
        long quoteId,
        int version,
        UpdateQuoteLinesRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var quote = await service.UpdateDraftLinesAsync(quoteId, version, request, cancellationToken);
            return quote is null ? NotFound() : Ok(quote);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
        catch (ConflictException exception)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = exception.Message });
        }
    }

    [HttpGet("{quoteId:long}/versions/{version:int}/pdf")]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> GetPdf(
        long quoteId,
        int version,
        CancellationToken cancellationToken)
    {
        var document = await service.GetPdfAsync(quoteId, version, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store";
        return File(document.Content, "application/pdf", document.FileName);
    }

    [HttpPost("{quoteId:long}/versions")]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> CreateRevision(
        long quoteId,
        CreateQuoteRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created,
                await service.CreateRevisionAsync(quoteId, request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
        catch (ConflictException exception)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = exception.Message });
        }
    }

    [HttpPatch("{quoteId:long}/versions/{version:int}/status")]
    [ServiceFilter(typeof(AdminApiKeyFilter))]
    public async Task<IActionResult> Transition(
        long quoteId,
        int version,
        ChangeQuoteStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status) || request.Status == QuoteStatus.Superseded)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "The requested quote status is invalid." });
        }

        try
        {
            var quote = await service.TransitionAsync(quoteId, version, request.Status, request.Note, cancellationToken);
            return quote is null ? NotFound() : Ok(quote);
        }
        catch (ConflictException exception)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = exception.Message });
        }
    }

    public sealed record ChangeQuoteStatusRequest(QuoteStatus Status, string? Note);
}