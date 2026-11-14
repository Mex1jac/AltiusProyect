using Altius.Api.Application.Catalog;
using Altius.Api.Application.ElevatorConfiguration;
using Altius.Api.Application.Quotes;
using Altius.Api.Domain.Catalog;
using Altius.Api.Domain.Quotes;

namespace Altius.Tests.Application;

public sealed class QuoteServiceTests
{
    private static readonly ElevatorSpec SymbioSpec = new(
        CapacityId: 3,
        StopPriceId: 27,
        Persons: 8,
        LoadKg: 630,
        Stops: 6,
        TravelMeters: 15,
        PitMm: 300,
        OverheadMm: 2300);

    [Fact]
    public async Task CreateAsync_UsesCurrentCatalogSnapshotForProductLines()
    {
        var quotes = new CapturingQuoteRepository();
        var catalog = new FakeCatalogRepository(new Product(7, 2, "EL-007", "Passenger elevator", null, "unit", 250m, "MXN", true));
        var service = new QuoteService(quotes, catalog, new FakeElevatorRepository());
        var request = new CreateQuoteRequest(
            new QuoteCustomerRequest("Customer", null, null, null),
            null,
            null,
            [new QuoteLineRequest(7, "Client name", null, null, 2, 1m)]);

        await service.CreateAsync(request, CancellationToken.None);

        var line = Assert.Single(quotes.Draft!.Lines);
        Assert.Equal(7, line.ProductId);
        Assert.Equal("EL-007", line.Sku);
        Assert.Equal("Passenger elevator", line.Name);
        Assert.Equal(250m, line.UnitPrice);
        Assert.Equal(500m, line.Subtotal);
        Assert.Equal(80m, line.TaxAmount);
        Assert.Null(line.Elevator);
    }

    [Fact]
    public async Task CreatePublicRequestAsync_UsesCurrentCatalogSnapshot()
    {
        var quotes = new CapturingQuoteRepository();
        var catalog = new FakeCatalogRepository(new Product(7, 2, "EL-007", "Passenger elevator", null, "unit", 250m, "MXN", true));
        var service = new QuoteService(quotes, catalog, new FakeElevatorRepository());

        await service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest("Customer", "customer@example.com", null, [new PublicQuoteLineRequest(7, 2)]),
            CancellationToken.None);

        Assert.Equal("Customer", quotes.Draft!.CustomerName);
        var line = Assert.Single(quotes.Draft.Lines);
        Assert.Equal(7, line.ProductId);
        Assert.Equal("EL-007", line.Sku);
        Assert.Equal(250m, line.UnitPrice);
        Assert.Equal(500m, line.Subtotal);
    }

    [Fact]
    public async Task CreatePublicRequestAsync_RequiresCustomerContact()
    {
        var service = new QuoteService(
            new CapturingQuoteRepository(),
            new FakeCatalogRepository(null),
            new FakeElevatorRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest("Customer", null, " ", [new PublicQuoteLineRequest(7, 1)]),
            CancellationToken.None));
    }

    [Fact]
    public async Task CreatePublicRequestAsync_RequiresAtLeastOneProduct()
    {
        var service = new QuoteService(
            new CapturingQuoteRepository(),
            new FakeCatalogRepository(null),
            new FakeElevatorRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest("Customer", null, "5551234567", []),
            CancellationToken.None));
    }

    [Fact]
    public async Task CreatePublicRequestAsync_RequiresPersonsAndFloorsForConfigurableProducts()
    {
        var service = new QuoteService(
            new CapturingQuoteRepository(),
            new FakeCatalogRepository(ConfigurableProduct()),
            new FakeElevatorRepository(new ElevatorSelection(SymbioSpec, null)));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest("Customer", "customer@example.com", null, [new PublicQuoteLineRequest(8, 1)]),
            CancellationToken.None));

        Assert.Equal("Persons and floors are required for this product.", exception.Message);
    }

    [Fact]
    public async Task CreatePublicRequestAsync_RejectsUnknownPersonsAndFloorsCombination()
    {
        var service = new QuoteService(
            new CapturingQuoteRepository(),
            new FakeCatalogRepository(ConfigurableProduct()),
            new FakeElevatorRepository(null));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest(
                "Customer",
                "customer@example.com",
                null,
                [new PublicQuoteLineRequest(8, 1, Persons: 5, Floors: 6)]),
            CancellationToken.None));

        Assert.Equal(
            "The selected persons and floors combination is not available for this product.",
            exception.Message);
    }

    [Fact]
    public async Task CreatePublicRequestAsync_SnapshotsElevatorSelectionAndCatalogPrice()
    {
        var quotes = new CapturingQuoteRepository();
        var service = new QuoteService(
            quotes,
            new FakeCatalogRepository(ConfigurableProduct()),
            new FakeElevatorRepository(new ElevatorSelection(SymbioSpec, PriceAmount: null)));

        await service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest(
                "Customer",
                "customer@example.com",
                null,
                [new PublicQuoteLineRequest(8, 1, Persons: 8, Floors: 6)]),
            CancellationToken.None);

        var line = Assert.Single(quotes.Draft!.Lines);
        Assert.Equal(185000m, line.UnitPrice);
        Assert.Equal(185000m, line.Subtotal);
        Assert.Equal(29600m, line.TaxAmount);
        Assert.Equal(SymbioSpec, line.Elevator);
    }

    [Fact]
    public async Task CreatePublicRequestAsync_PrefersPriceListAmountWhenPresent()
    {
        var quotes = new CapturingQuoteRepository();
        var service = new QuoteService(
            quotes,
            new FakeCatalogRepository(ConfigurableProduct()),
            new FakeElevatorRepository(new ElevatorSelection(SymbioSpec, PriceAmount: 500m)));

        await service.CreatePublicRequestAsync(
            new CreatePublicQuoteRequest(
                "Customer",
                "customer@example.com",
                null,
                [new PublicQuoteLineRequest(8, 2, Persons: 8, Floors: 6)]),
            CancellationToken.None);

        var line = Assert.Single(quotes.Draft!.Lines);
        Assert.Equal(500m, line.UnitPrice);
        Assert.Equal(1000m, line.Subtotal);
    }

    [Fact]
    public async Task CreateAsync_IgnoresPersonsAndFloorsForPlainProducts()
    {
        var quotes = new CapturingQuoteRepository();
        var catalog = new FakeCatalogRepository(new Product(7, 2, "EL-007", "Passenger elevator", null, "unit", 250m, "MXN", true));
        var service = new QuoteService(quotes, catalog, new FakeElevatorRepository());
        var request = new CreateQuoteRequest(
            new QuoteCustomerRequest("Customer", null, null, null),
            null,
            null,
            [new QuoteLineRequest(7, null, null, null, 1, null, 16, Persons: 8, Floors: 6)]);

        await service.CreateAsync(request, CancellationToken.None);

        var line = Assert.Single(quotes.Draft!.Lines);
        Assert.Null(line.Elevator);
        Assert.Equal(250m, line.UnitPrice);
    }

    [Fact]
    public async Task CreateAsync_AcceptsPricedManualLines()
    {
        var quotes = new CapturingQuoteRepository();
        var service = new QuoteService(quotes, new FakeCatalogRepository(null), new FakeElevatorRepository());
        var request = new CreateQuoteRequest(
            new QuoteCustomerRequest("Customer", null, null, "Metepec"),
            null,
            null,
            [new QuoteLineRequest(null, "Installation", null, "On-site work", 1, 1500m, 0)]);

        await service.CreateAsync(request, CancellationToken.None);

        var line = Assert.Single(quotes.Draft!.Lines);
        Assert.Null(line.ProductId);
        Assert.Equal("Installation", line.Name);
        Assert.Equal(1500m, line.UnitPrice);
        Assert.Equal(0m, line.TaxAmount);
    }

    [Fact]
    public async Task CreateAsync_RejectsManualLinesWithoutPrice()
    {
        var service = new QuoteService(
            new CapturingQuoteRepository(),
            new FakeCatalogRepository(null),
            new FakeElevatorRepository());
        var request = new CreateQuoteRequest(
            new QuoteCustomerRequest("Customer", null, null, null),
            null,
            null,
            [new QuoteLineRequest(null, "Installation", null, null, 1, null)]);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(request, CancellationToken.None));
    }

    private static Product ConfigurableProduct() =>
        new(8, 3, "TEST-20261105-86B16D-P02", "Comercial elevator", null, "unit", 185000m, "MXN", true, ElevatorModelId: 1);

    private sealed class CapturingQuoteRepository : IQuoteRepository
    {
        public QuoteDraft? Draft { get; private set; }

        public Task<QuoteView> CreateAsync(QuoteDraft draft, CancellationToken cancellationToken)
        {
            Draft = draft;
            return Task.FromResult(new QuoteView(
                1,
                draft.Number,
                1,
                QuoteStatus.Draft,
                draft.CustomerName,
                draft.CustomerEmail,
                draft.CustomerPhone,
                draft.CustomerAddress,
                "MXN",
                draft.ValidUntil,
                draft.Notes,
                draft.Totals.Subtotal,
                draft.Totals.TaxAmount,
                draft.Totals.Total,
                DateTime.UtcNow,
                null,
                draft.Lines.Select(line => new QuoteItemView(
                    line.ProductId,
                    line.Sku,
                    line.Name,
                    line.Description,
                    line.Quantity,
                    line.UnitPrice,
                    line.TaxRate,
                    line.Subtotal,
                    line.TaxAmount,
                    line.Total,
                    line.Elevator?.CapacityId,
                    line.Elevator?.StopPriceId,
                    line.Elevator?.Persons,
                    line.Elevator?.LoadKg,
                    line.Elevator?.Stops,
                    line.Elevator?.TravelMeters,
                    line.Elevator?.PitMm,
                    line.Elevator?.OverheadMm)).ToArray(),
                []));
        }

        public Task<QuoteView> CreateRevisionAsync(long quoteId, QuoteDraft draft, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<QuoteView?> GetAsync(long quoteId, int? version, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<QuoteView?> TransitionAsync(
            long quoteId,
            int version,
            QuoteStatus nextStatus,
            string? note,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeElevatorRepository(ElevatorSelection? selection = null)
        : IElevatorConfigurationRepository
    {
        public Task<ElevatorSelection?> ResolveAsync(
            long modelId,
            int persons,
            int floors,
            CancellationToken cancellationToken) =>
            Task.FromResult(selection);

        public Task<ElevatorOptionsView?> GetOptionsAsync(long modelId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeCatalogRepository(Product? product) : ICatalogRepository
    {
        public Task<Product?> GetProductAsync(long productId, CancellationToken cancellationToken) =>
            Task.FromResult(product?.Id == productId ? product : null);

        public Task<IReadOnlyList<ProductCategory>> GetCategoriesAsync(CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<ProductCategory?> GetCategoryAsync(long categoryId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<ProductCategory> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<ProductCategory?> UpdateCategoryAsync(long categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<bool> SetCategoryActiveAsync(long categoryId, bool isActive, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<Product>> GetProductsAsync(long? categoryId, bool includeInactive, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Product> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Product?> UpdateProductAsync(long productId, UpdateProductRequest request, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<bool> SetProductActiveAsync(long productId, bool isActive, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }
}
