using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Application.Commands;
using RestaurantesApp.Catalog.Domain.Aggregates;
using Xunit;

namespace RestaurantesApp.Catalog.Application.Tests;

public class CreateRestaurantHandlerTests
{
    private readonly IRestaurantRepository _repository = Substitute.For<IRestaurantRepository>();
    private readonly IIdGenerator _idGenerator = Substitute.For<IIdGenerator>();
    private readonly CreateRestaurantCommandHandler _handler;

    public CreateRestaurantHandlerTests()
    {
        _idGenerator.NewId().Returns(Guid.NewGuid());
        _handler = new CreateRestaurantCommandHandler(_repository, _idGenerator);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsSuccessWithId()
    {
        var command = new CreateRestaurantCommand("Pizza Palace", "123 Main St");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await _repository.Received(1).AddAsync(Arg.Any<Restaurant>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EmptyName_ThrowsArgumentException()
    {
        var command = new CreateRestaurantCommand("", "123 Main St");
        var act = () => _handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ArgumentException>();
    }
}
