using System.Globalization;
using Altius.Api.Application.Quotes;
using Altius.Api.Domain.Quotes;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Altius.Api.Infrastructure.Pdf;

/// <summary>
/// Renders a customer-facing quote PDF. Internal elevator measurements
/// (kilograms, pit and overhead) are intentionally left out.
/// </summary>
public sealed class QuotePdfGenerator : IQuotePdfGenerator
{
    private static readonly CultureInfo MexicanCulture = CultureInfo.GetCultureInfo("es-MX");

    static QuotePdfGenerator()
    {
        if (GlobalFontSettings.FontResolver is null)
        {
            GlobalFontSettings.FontResolver = new AltiusFontResolver();
        }
    }

    public byte[] Generate(QuoteView quote)
    {
        ArgumentNullException.ThrowIfNull(quote);

        var document = BuildDocument(quote);
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();

        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }

    private static Document BuildDocument(QuoteView quote)
    {
        var document = new Document();
        document.Info.Title = $"Cotización {quote.Number}";
        document.Info.Author = "Elevadores Altius";

        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2);

        AddHeader(section, quote);
        AddCustomer(section, quote);
        AddItems(section, quote);
        AddTotals(section, quote);
        AddNotes(section, quote);
        AddFooter(section);

        return document;
    }

    private static void AddHeader(Section section, QuoteView quote)
    {
        var title = section.AddParagraph("ELEVADORES ALTIUS");
        title.Format.Font.Size = 18;
        title.Format.Font.Bold = true;
        title.Format.Font.Color = new Color(15, 62, 110);
        title.Format.SpaceAfter = Unit.FromPoint(2);

        var subtitle = section.AddParagraph("Cotización");
        subtitle.Format.Font.Size = 12;
        subtitle.Format.SpaceAfter = Unit.FromPoint(10);

        var info = section.AddTable();
        info.AddColumn(Unit.FromCentimeter(4.5));
        info.AddColumn(Unit.FromCentimeter(4.5));
        info.AddColumn(Unit.FromCentimeter(4.5));
        info.AddColumn(Unit.FromCentimeter(3.5));

        var row = info.AddRow();
        AddLabelValue(row.Cells[0], "Folio", quote.Number);
        AddLabelValue(row.Cells[1], "Versión", quote.Version.ToString(CultureInfo.InvariantCulture));
        AddLabelValue(row.Cells[2], "Fecha", quote.CreatedAt.ToString("dd/MM/yyyy", MexicanCulture));
        AddLabelValue(
            row.Cells[3],
            "Vigencia",
            quote.ValidUntil?.ToString("dd/MM/yyyy", MexicanCulture) ?? "No especificada");

        var separator = section.AddParagraph();
        separator.Format.SpaceBefore = Unit.FromPoint(8);
        separator.Format.SpaceAfter = Unit.FromPoint(8);
        separator.Format.Borders.Bottom.Width = 1;
        separator.Format.Borders.Bottom.Color = new Color(200, 200, 200);
    }

    private static void AddCustomer(Section section, QuoteView quote)
    {
        var heading = section.AddParagraph("Datos del cliente");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 10;
        heading.Format.SpaceAfter = Unit.FromPoint(4);

        var table = section.AddTable();
        table.AddColumn(Unit.FromCentimeter(3));
        table.AddColumn(Unit.FromCentimeter(14));

        AddRow(table, "Nombre", quote.CustomerName);
        AddRow(table, "Correo", quote.CustomerEmail ?? "No especificado");
        AddRow(table, "Teléfono", quote.CustomerPhone ?? "No especificado");
        if (!string.IsNullOrWhiteSpace(quote.CustomerAddress))
        {
            AddRow(table, "Dirección", quote.CustomerAddress);
        }

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromPoint(6);
    }

    private static void AddItems(Section section, QuoteView quote)
    {
        var heading = section.AddParagraph("Conceptos");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 10;
        heading.Format.SpaceAfter = Unit.FromPoint(4);

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = new Color(210, 210, 210);
        table.AddColumn(Unit.FromCentimeter(5.0));
        table.AddColumn(Unit.FromCentimeter(3.6));
        table.AddColumn(Unit.FromCentimeter(1.1));
        table.AddColumn(Unit.FromCentimeter(3.4));
        table.AddColumn(Unit.FromCentimeter(3.9));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Shading.Color = new Color(235, 240, 246);
        header.Format.Font.Bold = true;
        SetCell(header.Cells[0], "Producto", ParagraphAlignment.Left);
        SetCell(header.Cells[1], "Configuración", ParagraphAlignment.Left);
        SetCell(header.Cells[2], "Cant.");
        SetCell(header.Cells[3], "P. unitario");
        SetCell(header.Cells[4], "Importe");

        foreach (var item in quote.Items)
        {
            var row = table.AddRow();
            var name = row.Cells[0].AddParagraph(item.Name);
            if (!string.IsNullOrWhiteSpace(item.Sku))
            {
                var sku = row.Cells[0].AddParagraph(item.Sku);
                sku.Format.Font.Size = 8;
                sku.Format.Font.Color = new Color(110, 110, 110);
            }

            if (!string.IsNullOrWhiteSpace(item.Description))
            {
                var description = row.Cells[0].AddParagraph(item.Description);
                description.Format.Font.Size = 8;
                description.Format.Font.Color = new Color(110, 110, 110);
            }

            SetCell(row.Cells[1], FormatConfiguration(item), ParagraphAlignment.Left);
            SetCell(row.Cells[2], item.Quantity.ToString("0.##", MexicanCulture));
            SetCell(row.Cells[3], FormatMoney(item.UnitPrice, quote.Currency));
            SetCell(row.Cells[4], FormatMoney(item.Total, quote.Currency));
        }

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromPoint(6);
    }

    private static void AddTotals(Section section, QuoteView quote)
    {
        var table = section.AddTable();
        table.Rows.LeftIndent = Unit.FromCentimeter(8);
        table.AddColumn(Unit.FromCentimeter(5.5));
        table.AddColumn(Unit.FromCentimeter(3.5));

        AddTotalRow(table, "Subtotal", FormatMoney(quote.Subtotal, quote.Currency), false);
        AddTotalRow(table, "IVA", FormatMoney(quote.TaxAmount, quote.Currency), false);
        AddTotalRow(table, "Total", FormatMoney(quote.Total, quote.Currency), true);
    }

    private static void AddNotes(Section section, QuoteView quote)
    {
        if (string.IsNullOrWhiteSpace(quote.Notes))
        {
            return;
        }

        var heading = section.AddParagraph("Notas");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 10;
        heading.Format.SpaceBefore = Unit.FromPoint(10);
        heading.Format.SpaceAfter = Unit.FromPoint(4);

        var notes = section.AddParagraph(quote.Notes);
        notes.Format.Font.Size = 9;
    }

    private static void AddFooter(Section section)
    {
        var footer = section.Footers.Primary.AddParagraph(
            "Elevadores Altius · ventas@elevadoresaltius.com · +52 55-7182-2000 · Metepec, Estado de México");
        footer.Format.Font.Size = 8;
        footer.Format.Font.Color = new Color(110, 110, 110);
        footer.Format.Alignment = ParagraphAlignment.Center;
    }

    private static void AddLabelValue(Cell cell, string label, string value)
    {
        var labelParagraph = cell.AddParagraph(label);
        labelParagraph.Format.Font.Size = 8;
        labelParagraph.Format.Font.Color = new Color(110, 110, 110);

        var valueParagraph = cell.AddParagraph(value);
        valueParagraph.Format.Font.Bold = true;
    }

    private static void AddRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        var labelParagraph = row.Cells[0].AddParagraph($"{label}:");
        labelParagraph.Format.Font.Color = new Color(110, 110, 110);
        row.Cells[1].AddParagraph(value);
    }

    private static void AddTotalRow(Table table, string label, string value, bool isTotal)
    {
        var row = table.AddRow();
        row.Format.Font.Bold = isTotal;
        row.TopPadding = Unit.FromPoint(2);
        row.BottomPadding = Unit.FromPoint(2);
        row.Cells[0].AddParagraph(label);
        var amount = row.Cells[1].AddParagraph(value);
        amount.Format.Alignment = ParagraphAlignment.Right;
    }

    private static void SetCell(
        Cell cell,
        string value,
        ParagraphAlignment alignment = ParagraphAlignment.Right)
    {
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = alignment;
    }

    private static string FormatConfiguration(QuoteItemView item)
    {
        if (item.ElevatorPersons is not int persons)
        {
            return "—";
        }

        return item.ElevatorStops is short stops
            ? $"{persons} personas / {stops} pisos"
            : $"{persons} personas";
    }

    private static string FormatMoney(decimal amount, string currency) =>
        string.Format(MexicanCulture, "{0} {1:N2}", currency, amount);
}
