using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Application.Authentication.Commands;
using RestaurantesApp.Identity.Domain.Aggregates;
using RestaurantesApp.Identity.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Identity.Application.Tests;

public class LoginCommandHandlerTests
{
    private readonly IUserRepository _repository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenStore _tokenStore = Substitute.For<ITokenStore>();
    private readonly LoginCommandHandler _handler;

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public LoginCommandHandlerTests()
    {
        _tokenStore.IssueAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns("test-token-abc");
        _handler = new LoginCommandHandler(_repository, _hasher, _tokenStore);
    }

    private static User CreateActiveUser(string email = "alice@example.com", string role = "Customer")
    {
        var hash = PasswordHash.Restore("pbkdf2-sha256:100000:salt:hash");
        var result = User.Create(
            UserId.From(Guid.NewGuid()),
            EmailAddress.From(email),
            hash,
            [role],
            null,
            Now);
        return result.Value!;
    }

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsToken()
    {
        var user = CreateActiveUser();
        _repository.FindByEmailAsync(Arg.Any<EmailAddress>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<PasswordHash>()).Returns(true);

        var result = await _handler.Handle(new LoginCommand("alice@example.com", "password"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Token.Should().Be("test-token-abc");
        result.Value.UserId.Should().Be(user.Id.Value);
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsFailure()
    {
        var user = CreateActiveUser();
        _repository.FindByEmailAsync(Arg.Any<EmailAddress>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<PasswordHash>()).Returns(false);

        var result = await _handler.Handle(new LoginCommand("alice@example.com", "wrongpassword"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("invalid-credentials");
    }

    [Fact]
    public async Task Handle_UnknownEmail_ReturnsFailure()
    {
        _repository.FindByEmailAsync(Arg.Any<EmailAddress>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var result = await _handler.Handle(new LoginCommand("unknown@example.com", "password"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("invalid-credentials");
    }

    [Fact]
    public async Task Handle_DeactivatedUser_ReturnsFailure()
    {
        var user = CreateActiveUser();
        user.Deactivate();
        _repository.FindByEmailAsync(Arg.Any<EmailAddress>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<PasswordHash>()).Returns(true);

        var result = await _handler.Handle(new LoginCommand("alice@example.com", "password"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("account-deactivated");
    }
}
