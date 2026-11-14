using System.Text.RegularExpressions;

namespace Altius.Tests.Database;

/// <summary>
/// Guards the generated seed file of the Symbio price list (TR.220.27.04).
/// The seed is checked in as SQL, so these tests verify that the extracted
/// data keeps its shape: 8 capacities keyed by load + persons, 14 stop rows
/// per capacity and the pit/overhead tables linked to each capacity.
/// </summary>
public sealed class ElevatorSymbioSeedTests
{
    private static readonly (int LoadKg, int Persons)[] ExpectedCapacities =
    [
        (320, 4),
        (450, 6),
        (630, 8),
        (800, 10),
        (1000, 13),
        (1125, 15),
        (1250, 16),
        (1600, 21)
    ];

    private static readonly string SeedSql = ReadSeedSql();

    [Fact]
    public void Seed_DeclaresTheModelAndTheEightCapacities()
    {
        Assert.Contains("VALUES ('SYM', 'Symbio', 'TR.220.27.04')", SeedSql);

        var matches = Regex.Matches(
            SeedSql,
            @"@model_id, (?<kg>\d+), (?<persons>\d+), (?<speed>\d+\.\d\d), '(?<title>[^']+)', (?<sort>\d+)\)");

        Assert.Equal(ExpectedCapacities.Length, matches.Count);

        var actual = matches
            .Select(m => (LoadKg: int.Parse(m.Groups["kg"].Value), Persons: int.Parse(m.Groups["persons"].Value)))
            .ToArray();

        Assert.Equal(ExpectedCapacities, actual);

        foreach (Match match in matches)
        {
            var title = match.Groups["title"].Value;
            Assert.Equal($"{match.Groups["kg"].Value} Kg ({match.Groups["persons"].Value} Pers.) 1 m/s", title);
            Assert.Equal("1.00", match.Groups["speed"].Value);
        }
    }

    [Fact]
    public void Seed_ContainsFourteenStopRowsPerCapacity()
    {
        var blocks = CapacityBlocks();

        Assert.Equal(ExpectedCapacities.Length, blocks.Count);

        foreach (var (_, body) in blocks)
        {
            var rows = Regex.Matches(body, @"\(@capacity_id, (?<stops>\d+), (?<meters>\d+)\)");
            Assert.Equal(14, rows.Count);
        }
    }

    [Fact]
    public void Seed_StopRowsFollowTheSourceDistanceRule()
    {
        foreach (var (_, body) in CapacityBlocks())
        {
            var rows = Regex.Matches(body, @"\(@capacity_id, (?<stops>\d+), (?<meters>\d+)\)")
                .Select(m => (Stops: int.Parse(m.Groups["stops"].Value), Meters: int.Parse(m.Groups["meters"].Value)))
                .ToArray();

            Assert.Equal(Enumerable.Range(2, 14), rows.Select(r => r.Stops));

            foreach (var row in rows)
            {
                Assert.Equal(3 * (row.Stops - 1), row.Meters);
            }
        }
    }

    [Fact]
    public void Seed_KeepsPriceEmpty()
    {
        Assert.Contains("INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)", SeedSql);
        Assert.DoesNotContain("INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters, price_amount)", SeedSql);
        Assert.DoesNotContain("'EUR'", SeedSql);
    }

    [Fact]
    public void Seed_LinksStandardAndMinimumDimensionsToEachCapacity()
    {
        var standard = Regex.Matches(SeedSql, @"INSERT INTO elevator_standard_dimensions \(capacity_id, pit_mm, overhead_mm\)\s+VALUES \(@capacity_id, (?<pit>\d+), (?<over>\d+)\)");
        Assert.Equal(ExpectedCapacities.Length, standard.Count);
        Assert.All(standard, m => Assert.Equal(("1200", "3700"), (m.Groups["pit"].Value, m.Groups["over"].Value)));

        var minimum = Regex.Matches(SeedSql, @"INSERT INTO elevator_minimum_dimensions \(capacity_id, pit_mm, overhead_mm, overhead_note\)\s+VALUES \(@capacity_id, (?<pit>\d+), (?<over>\d+|NULL), (?<note>NULL|'[^']*')\)");
        Assert.Equal(ExpectedCapacities.Length, minimum.Count);

        Assert.Contains(minimum, m => m.Groups["pit"].Value == "300" && m.Groups["over"].Value == "2300");
        Assert.Contains(minimum, m => m.Groups["pit"].Value == "750" && m.Groups["over"].Value == "2600");
        Assert.Contains(minimum, m => m.Groups["pit"].Value == "750" && m.Groups["over"].Value == "NULL" && m.Groups["note"].Value == "'CONSULTAR'");
    }

    [Fact]
    public void Seed_IsIdempotent()
    {
        // Every INSERT has an ON DUPLICATE KEY UPDATE clause, so re-running the seed is safe.
        var inserts = Regex.Matches(SeedSql, @"INSERT INTO \w+").Count;
        var duplicates = Regex.Matches(SeedSql, "ON DUPLICATE KEY UPDATE").Count;

        Assert.True(inserts > 0);
        Assert.Equal(inserts, duplicates);
    }

    private static List<(int LoadKg, string Body)> CapacityBlocks()
    {
        var blocks = new List<(int, string)>();
        var matches = Regex.Matches(
            SeedSql,
            @"SET @capacity_id = \(SELECT capacity_id FROM elevator_capacities\s+WHERE model_id = @model_id AND load_kg = (?<kg>\d+) AND persons = \d+\);(?<body>.*?)(?=SET @capacity_id|INSERT INTO elevator_standard_dimensions)",
            RegexOptions.Singleline);

        foreach (Match match in matches)
        {
            blocks.Add((int.Parse(match.Groups["kg"].Value), match.Groups["body"].Value));
        }

        return blocks;
    }

    private static string ReadSeedSql()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ElevadoresAltius.slnx")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("Repository root (ElevadoresAltius.slnx) was not found.");
        }

        var seedPath = Path.Combine(
            directory.FullName,
            "Backend",
            "Altius.Api",
            "Infrastructure",
            "Database",
            "seed",
            "elevator_sym_seed.sql");

        return File.ReadAllText(seedPath);
    }
}
