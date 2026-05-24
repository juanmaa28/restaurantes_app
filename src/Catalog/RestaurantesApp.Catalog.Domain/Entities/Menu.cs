using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Domain.Entities;

public sealed class Menu : Entity<MenuId>
{
    private readonly List<Category> _categories = [];

    public string Name { get; private set; }
    public IReadOnlyList<Category> Categories => _categories.AsReadOnly();

    private Menu() { Name = ""; }

    internal Menu(MenuId id, string name) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Menu name is required.", nameof(name));
        Name = name;
    }

    internal Category AddCategory(CategoryId id, string name, int displayOrder)
    {
        var category = new Category(id, name, displayOrder);
        _categories.Add(category);
        return category;
    }

    internal Category GetCategory(CategoryId categoryId) =>
        _categories.FirstOrDefault(c => c.Id == categoryId)
        ?? throw new KeyNotFoundException($"Category {categoryId} not found in menu {Id}.");

    internal void RemoveCategory(CategoryId categoryId)
    {
        var category = GetCategory(categoryId);
        _categories.Remove(category);
    }
}
