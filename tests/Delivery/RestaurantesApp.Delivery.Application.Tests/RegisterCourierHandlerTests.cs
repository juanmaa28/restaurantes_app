using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.Couriers.Commands;
using RestaurantesApp.Delivery.Domain.Aggregates;
using Xunit;

namespace RestaurantesApp.Delivery.Application.Tests;

public class RegisterCourierHandlerTests
{
    private readonly ICourierRepository _repository = Substitute.For<ICourierRepository>();
    private readonly IIdGenerator _idGenerator = Substitute.For<IIdGenerator>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly RegisterCourierCommandHandler _handler;

    public RegisterCourierHandlerTests()
    {
        _idGenerator.NewId().Returns(Guid.NewGuid());
        _clock.UtcNow.Returns(DateTimeOffset.UtcNow);
        _handler = new RegisterCourierCommandHandler(_repository, _idGenerator, _clock);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsCourierIdAndSaves()
    {
        var command = new RegisterCourierCommand("Alice", "+1-555-0001");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await _repository.Received(1).AddAsync(Arg.Any<Courier>(), Arg.Any<CancellationToken>());
    }
}
