using System.Text;
using Altius.Api.Application.Quotes;
using Altius.Api.Domain.Quotes;
using Altius.Api.Infrastructure.Pdf;
using PdfSharp.Pdf.IO;

namespace Altius.Tests.Infrastructure;

public sealed class QuotePdfGeneratorTests
{
    private static readonly DateTime CreatedAt = new(2026, 11, 17, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Generate_ProducesReadablePdfDocument()
    {
        var generator = new QuotePdfGenerator();

        var content = generator.Generate(Quote());

        Assert.True(content.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(content, 0, 5));

        using var stream = new MemoryStream(content);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.True(document.PageCount >= 1);
    }

    [Fact]
    public void Generate_SupportsQuotesWithoutElevatorLines()
    {
        var generator = new QuotePdfGenerator();
        var quote = Quote() with
        {
            Items =
            [
                new QuoteItemView(
                    null,
                    "INST-01",
                    "Instalación",
                    "Trabajo en sitio",
                    1,
                    2500m,
                    16,
                    2500m,
                    400m,
                    2900m,
                    ItemId: 20)
            ],
            Subtotal = 2500m,
            TaxAmount = 400m,
            Total = 2900m
        };

        var content = generator.Generate(quote);

        using var stream = new MemoryStream(content);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.True(document.PageCount >= 1);
    }

    [Fact]
    public void Generate_RejectsNullQuote()
    {
        var generator = new QuotePdfGenerator();

        Assert.Throws<ArgumentNullException>(() => generator.Generate(null!));
    }

    private static QuoteView Quote() =>
        new(
            12,
            "COT-2026-ABCDEFGHIJ",
            2,
            QuoteStatus.Sent,
            "Cliente de Prueba",
            "cliente@example.com",
            "+52 55 1234 5678",
            "Av. Siempre Viva 123, Metepec",
            "MXN",
            new DateTime(2026, 12, 31),
            "Precios sujetos a cambio sin previo aviso.",
            185000m,
            29600m,
            214600m,
            CreatedAt,
            CreatedAt.AddHours(1),
            [
                new QuoteItemView(
                    8,
                    "EL-COM-008",
                    "Elevador comercial",
                    "Elevador de pasajeros",
                    1,
                    185000m,
                    16,
                    185000m,
                    29600m,
                    214600m,
                    ElevatorCapacityId: 3,
                    ElevatorStopPriceId: 27,
                    ElevatorPersons: 8,
                    ElevatorLoadKg: 630,
                    ElevatorStops: 6,
                    ElevatorTravelMeters: 15,
                    ElevatorPitMm: 300,
                    ElevatorOverheadMm: 2300,
                    ItemId: 33)
            ],
            [
                new QuoteHistoryView(null, "draft", CreatedAt, null),
                new QuoteHistoryView("draft", "sent", CreatedAt.AddHours(1), "Sent to the customer.")
            ]);
}
