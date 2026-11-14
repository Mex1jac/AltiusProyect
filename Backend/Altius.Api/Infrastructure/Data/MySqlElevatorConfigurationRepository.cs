using Altius.Api.Application.ElevatorConfiguration;
using Altius.Api.Domain.Quotes;
using Dapper;
using MySqlConnector;

namespace Altius.Api.Infrastructure.Data;

public sealed class MySqlElevatorConfigurationRepository(MySqlConnectionFactory connectionFactory)
    : IElevatorConfigurationRepository
{
    /// <summary>
    /// Resolves one capacity and one stops row for the model. One floor equals
    /// one stop. Minimum pit/overhead are preferred and fall back to the
    /// standard dimensions when the minimum row is missing.
    /// </summary>
    public async Task<ElevatorSelection?> ResolveAsync(
        long modelId,
        int persons,
        int floors,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        var row = await connection.QuerySingleOrDefaultAsync<SelectionRow>(new CommandDefinition(
            """
            SELECT c.capacity_id AS CapacityId, c.load_kg AS LoadKg, c.persons AS Persons,
                   s.stop_price_id AS StopPriceId, s.stops AS Stops,
                   s.travel_meters AS TravelMeters, s.price_amount AS PriceAmount,
                   COALESCE(CASE WHEN mi.capacity_id IS NULL THEN sd.pit_mm ELSE mi.pit_mm END, 0) AS PitMm,
                   CASE WHEN mi.capacity_id IS NULL THEN sd.overhead_mm ELSE mi.overhead_mm END AS OverheadMm
            FROM elevator_capacities c
            INNER JOIN elevator_stop_prices s ON s.capacity_id = c.capacity_id AND s.stops = @Floors
            LEFT JOIN elevator_standard_dimensions sd ON sd.capacity_id = c.capacity_id
            LEFT JOIN elevator_minimum_dimensions mi ON mi.capacity_id = c.capacity_id
            WHERE c.model_id = @ModelId AND c.persons = @Persons AND c.is_active = TRUE
            """,
            new { ModelId = modelId, Persons = persons, Floors = floors },
            cancellationToken: cancellationToken));

        return row is null
            ? null
            : new ElevatorSelection(
                new ElevatorSpec(
                    row.CapacityId,
                    row.StopPriceId,
                    row.Persons,
                    row.LoadKg,
                    row.Stops,
                    row.TravelMeters,
                    row.PitMm,
                    row.OverheadMm),
                row.PriceAmount);
    }

    public async Task<ElevatorOptionsView?> GetOptionsAsync(long modelId, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        var persons = (await connection.QueryAsync<int>(new CommandDefinition(
            """
            SELECT persons
            FROM elevator_capacities
            WHERE model_id = @ModelId AND is_active = TRUE
            ORDER BY persons
            """,
            new { ModelId = modelId },
            cancellationToken: cancellationToken))).AsList();

        if (persons.Count == 0)
        {
            return null;
        }

        var range = await connection.QuerySingleAsync<StopRangeRow>(new CommandDefinition(
            """
            SELECT MIN(s.stops) AS MinFloors, MAX(s.stops) AS MaxFloors
            FROM elevator_stop_prices s
            INNER JOIN elevator_capacities c ON c.capacity_id = s.capacity_id
            WHERE c.model_id = @ModelId AND c.is_active = TRUE
            """,
            new { ModelId = modelId },
            cancellationToken: cancellationToken));

        return new ElevatorOptionsView(persons, range.MinFloors, range.MaxFloors);
    }

    private sealed class SelectionRow
    {
        public long CapacityId { get; init; }
        public long StopPriceId { get; init; }
        public int Persons { get; init; }
        public int LoadKg { get; init; }
        public short Stops { get; init; }
        public short TravelMeters { get; init; }
        public decimal? PriceAmount { get; init; }
        public int PitMm { get; init; }
        public int? OverheadMm { get; init; }
    }

    private sealed class StopRangeRow
    {
        public int MinFloors { get; init; }
        public int MaxFloors { get; init; }
    }
}
