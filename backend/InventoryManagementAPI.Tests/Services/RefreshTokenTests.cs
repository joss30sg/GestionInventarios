using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using InventoryManagementAPI.Application.Interfaces;
using InventoryManagementAPI.Domain.Entities;
using InventoryManagementAPI.Infrastructure.Data;
using InventoryManagementAPI.Infrastructure.Services;

namespace InventoryManagementAPI.Tests.Services;

public class RefreshTokenTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;

    public RefreshTokenTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"RefreshTokenDb_{Guid.NewGuid()}")
            .Options;
        _context = new ApplicationDbContext(options);

        var tokenService = new Mock<IJwtTokenService>();
        tokenService.Setup(t => t.GenerateToken(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns("access-token");
        _authService = new AuthService(_context, tokenService.Object, new Mock<ILogger<AuthService>>().Object);

        _context.Users.Add(new User { Id = 1, Username = "admin", Email = "admin@test.local", PasswordHash = "x", Role = UserRole.Admin, IsActive = true });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task IssueRefreshTokenAsync_StoresOnlyTheHash()
    {
        var token = await _authService.IssueRefreshTokenAsync(1);

        var stored = await _context.RefreshTokens.SingleAsync();
        stored.TokenHash.Should().NotBe(token).And.HaveLength(64);
        stored.ExpiresAt.Should().BeAfter(DateTime.UtcNow.AddDays(6));
    }

    [Fact]
    public async Task RefreshAsync_RotatesTheTokenAndReturnsNewAccessToken()
    {
        var token = await _authService.IssueRefreshTokenAsync(1);

        var result = await _authService.RefreshAsync(token);

        result.Response.Success.Should().BeTrue();
        result.Response.Token.Should().Be("access-token");
        result.Response.User!.Username.Should().Be("admin");
        result.RefreshToken.Should().NotBeNullOrEmpty().And.NotBe(token);
        (await _context.RefreshTokens.CountAsync(r => r.RevokedAt == null)).Should().Be(1);
    }

    [Fact]
    public async Task RefreshAsync_ReusingARotatedToken_RevokesAllSessions()
    {
        var first = await _authService.IssueRefreshTokenAsync(1);
        var second = (await _authService.RefreshAsync(first)).RefreshToken!;

        var reuse = await _authService.RefreshAsync(first);

        reuse.Response.Success.Should().BeFalse();
        (await _authService.RefreshAsync(second)).Response.Success.Should().BeFalse();
        (await _context.RefreshTokens.AnyAsync(r => r.RevokedAt == null)).Should().BeFalse();
    }

    [Fact]
    public async Task RefreshAsync_AfterLogout_Fails()
    {
        var token = await _authService.IssueRefreshTokenAsync(1);

        await _authService.RevokeRefreshTokenAsync(token);

        (await _authService.RefreshAsync(token)).Response.Success.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshAsync_WithExpiredOrUnknownToken_Fails()
    {
        _context.RefreshTokens.Add(new RefreshToken { UserId = 1, TokenHash = new string('A', 64), ExpiresAt = DateTime.UtcNow.AddMinutes(-1) });
        await _context.SaveChangesAsync();

        (await _authService.RefreshAsync("desconocido")).Response.Success.Should().BeFalse();
        (await _authService.RefreshAsync("")).Response.Success.Should().BeFalse();
    }
}
