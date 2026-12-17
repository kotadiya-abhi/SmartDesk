using Microsoft.EntityFrameworkCore;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Tests.Helpers;

public static class DbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}
