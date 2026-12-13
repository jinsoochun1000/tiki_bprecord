using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;

namespace tikibprecord.Tests.Infrastructure;

public class GlucoseRecordRepositoryTests
{
    [Fact]
    public async Task Crud_RoundTrip_StoresTimingCode()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new GlucoseRecordRepository(db.Factory);

        var added = await repo.AddAsync(new GlucoseRecord
        {
            MeasuredAt = new DateTime(2026, 12, 11, 9, 0, 0),
            Glucose = 142,
            Timing = GlucoseTiming.AfterMeal2H,
        });
        Assert.Equal("AFTER_MEAL_2H", await db.ScalarAsync($"SELECT TIMING FROM TB_GLUCOSE_RECORD WHERE ID = {added.Id}"));

        added.Glucose = 98;
        added.Timing = GlucoseTiming.Fasting;
        Assert.True(await repo.UpdateAsync(added));
        var loaded = await repo.GetByIdAsync(added.Id);
        Assert.Equal(98, loaded!.Glucose);
        Assert.Equal(GlucoseTiming.Fasting, loaded.Timing);

        var deleted = await repo.DeleteAsync(added.Id);
        Assert.Equal(0, await repo.CountAsync());
        await repo.RestoreAsync(deleted!);
        Assert.Equal(1, await repo.CountAsync());
    }

    [Theory]
    [InlineData(19)]
    [InlineData(601)]
    public async Task Add_OutOfRange_IsRejectedByDatabase(int glucose)
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new GlucoseRecordRepository(db.Factory);

        await Assert.ThrowsAsync<DbUpdateException>(() => repo.AddAsync(new GlucoseRecord
        {
            MeasuredAt = new DateTime(2026, 12, 11, 9, 0, 0),
            Glucose = glucose,
            Timing = GlucoseTiming.Random,
        }));
    }
}
