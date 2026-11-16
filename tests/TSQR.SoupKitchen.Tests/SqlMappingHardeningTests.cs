using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

namespace TSQR.SoupKitchen.Tests;

public sealed class SqlMappingHardeningTests
{
    private static readonly ISqlEntityMapping[] Mappings =
    [
        new EventMapping(),
        new MealMapping(),
        new GuestMapping(),
        new VolunteerMapping(),
        new DonationMapping(),
    ];

    [Fact]
    public void EveryGetByIdStatementUsesExplicitColumnsAndFiltersSoftDeletedRows()
    {
        foreach (var mapping in Mappings)
        {
            Assert.DoesNotContain("SELECT *", mapping.GetByIdSql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("DeletedAt IS NULL", mapping.GetByIdSql);
            Assert.Contains("xmin::text::bigint AS RowVersion", mapping.GetByIdSql);
        }
    }

    [Fact]
    public void EveryUpdateStatementChecksAndReturnsRowVersion()
    {
        foreach (var mapping in Mappings)
        {
            Assert.Contains("xmin::text::bigint = @RowVersion", mapping.UpdateSql);
            Assert.EndsWith("RETURNING xmin::text::bigint", mapping.UpdateSql.TrimEnd());
            Assert.Contains("DeletedAt IS NULL", mapping.UpdateSql);
        }
    }

    [Fact]
    public void EveryDeleteStatementIsASoftDeleteAndChecksRowVersion()
    {
        foreach (var mapping in Mappings)
        {
            Assert.DoesNotContain("DELETE FROM", mapping.DeleteSql, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("UPDATE ", mapping.DeleteSql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("DeletedAt = NOW()", mapping.DeleteSql);
            Assert.Contains("DeletedBy = @DeletedBy", mapping.DeleteSql);
            Assert.Contains("xmin::text::bigint = @RowVersion", mapping.DeleteSql);
        }
    }
}
