using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using SmartDesk.Application.DTOs;
using SmartDesk.Domain.Constants;
using SmartDesk.Infrastructure.Data;
using SmartDesk.Infrastructure.Services;
using SmartDesk.Tests.Helpers;

namespace SmartDesk.Tests.Services;

public class AuthServiceTests
{
    private static AuthService CreateService(out AppDbContext db)
    {
        db = DbContextFactory.Create();
        var config = new Mock<IConfiguration>();
        config.Setup(c => c["Jwt:Key"]).Returns("unit-test-signing-key-0123456789abcdef");
        config.Setup(c => c["Jwt:ExpiryInMinutes"]).Returns("30");
        return new AuthService(db, config.Object);
    }

    [Fact]
    public async Task RegisterAsync_AlwaysCreatesNormalUser()
    {
        var svc = CreateService(out var db);

        var result = await svc.RegisterAsync(new RegisterRequest
        {
            FirstName = "New", LastName = "Person", Email = "new@test.com", Password = "Password@1"
        });

        result.Role.Should().Be(Roles.User);
        db.Users.Single().Role.Should().Be(Roles.User);
    }

    [Fact]
    public async Task CreateAgentAsync_CreatesAgent()
    {
        var svc = CreateService(out var db);

        await svc.CreateAgentAsync(new CreateAgentRequest
        {
            FirstName = "New", LastName = "Agent", Email = "agent@test.com", Password = "Password@1"
        });

        db.Users.Single().Role.Should().Be(Roles.Agent);
    }

    [Fact]
    public async Task EnsureAdminAsync_CreatesOnlyTheFirstAdmin()
    {
        var svc = CreateService(out var db);

        await svc.EnsureAdminAsync("first@test.com", "Password@1");
        await svc.EnsureAdminAsync("second@test.com", "Password@1");

        db.Users.Single().Email.Should().Be("first@test.com");
    }
}
