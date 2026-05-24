using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Application.Commands;
using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Catalog.Application.Tests;

public class AddCategoryHandlerTests
{
    private readonly IRestaurantRepository _repository = Substitute.For<IRestaurantRepository>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IIdGenerator _idGenerator = Substitute.For<IIdGenerator>();
    private readonly AddCategoryCommandHandler _handler;

    private static readonly Guid RestaurantGuid = Guid.NewGuid();
    private static readonly Guid MenuGuid = Guid.NewGuid();

    public AddCategoryHandlerTests()
    {
        _idGenerator.NewId().Returns(Guid.NewGuid());

        var restaurant = Restaurant.Create(
            RestaurantId.From(RestaurantGuid), "Test Restaurant", "1 Test St");
        restaurant.AddMenu(MenuId.From(MenuGuid), "Menu");

        _repository.GetByIdAsync(Arg.Any<RestaurantId>(), Arg.Any<CancellationToken>())
            .Returns(restaurant);

        _handler = new AddCategoryCommandHandler(_repository, _currentUser, _idGenerator);
    }

    [Fact]
    public async Task Handle_PlatformAdmin_CanAddCategoryToAnyRestaurant()
    {
        _currentUser.RestaurantId.Returns((Guid?)null);

        var result = await _handler.Handle(
            new AddCategoryCommand(RestaurantGuid, MenuGuid, "Starters", 1),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).UpdateAsync(Arg.Any<Restaurant>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RestaurantPersonnel_CanAddCategoryToOwnRestaurant()
    {
        _currentUser.RestaurantId.Returns(RestaurantGuid);

        var result = await _handler.Handle(
            new AddCategoryCommand(RestaurantGuid, MenuGuid, "Mains", 2),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RestaurantPersonnel_CannotAddCategoryToOtherRestaurant()
    {
        var otherRestaurantId = Guid.NewGuid();
        _currentUser.RestaurantId.Returns(otherRestaurantId);

        var result = await _handler.Handle(
            new AddCategoryCommand(RestaurantGuid, MenuGuid, "Starters", 1),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("access-denied");
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Restaurant>(), Arg.Any<CancellationToken>());
    }
}
