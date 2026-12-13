using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace tikibprecord.Infrastructure.Persistence;

/// <summary>dotnet ef migrations 명령 전용. 앱 실행 중에는 쓰지 않는다.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time.db3")
            .Options;
        return new AppDbContext(options);
    }
}
