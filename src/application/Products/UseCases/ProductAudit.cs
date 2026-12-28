using application.Common;
using application.Products.Dtos;
using domain.Audit;

namespace application.Products.UseCases;

/// <summary>Entradas de bitácora de un producto (BE-02 D-02). Se agregan antes de guardar el producto.</summary>
internal static class ProductAudit
{
    private const string EntityType = "Producto";

    public static void Created(IAuditRepository audit, Actor actor, ProductResponse product) =>
        Add(audit, actor, AuditActions.ProductCreated, product.Id, before: null, Fields(product));

    public static void Deleted(IAuditRepository audit, Actor actor, ProductResponse product) =>
        Add(audit, actor, AuditActions.ProductDeleted, product.Id, Fields(product), after: null);

    /// <summary>
    /// Una entrada por cambio de precio, otra por cambio de estado y una sola para el resto de los campos.
    /// Sin cambios no agrega nada.
    /// </summary>
    public static void Updated(IAuditRepository audit, Actor actor, ProductResponse previous, ProductResponse current)
    {
        var before = Fields(previous);
        var after = Fields(current);
        var changed = after.Keys.Where(field => !Equals(before[field], after[field])).ToList();

        if (changed.Remove("price"))
        {
            AddChange(AuditActions.PriceChanged, ["price"]);
        }

        if (changed.Remove("isActive"))
        {
            AddChange(
                current.IsActive ? AuditActions.ProductActivated : AuditActions.ProductDeactivated,
                ["isActive"]);
        }

        if (changed.Count > 0)
        {
            AddChange(AuditActions.ProductEdited, changed);
        }

        void AddChange(string action, IReadOnlyList<string> fields) =>
            Add(
                audit,
                actor,
                action,
                current.Id,
                fields.ToDictionary(field => field, field => before[field]),
                fields.ToDictionary(field => field, field => after[field]));
    }

    private static Dictionary<string, object?> Fields(ProductResponse product) => new()
    {
        ["name"] = product.Name,
        ["sku"] = product.Sku,
        ["price"] = product.Price,
        ["description"] = product.Description,
        ["barcode"] = product.Barcode,
        ["categoryId"] = product.CategoryId,
        ["isActive"] = product.IsActive,
    };

    private static void Add(
        IAuditRepository audit,
        Actor actor,
        string action,
        Guid productId,
        Dictionary<string, object?>? before,
        Dictionary<string, object?>? after) =>
        audit.Add(AuditEntry.Create(
            actor.Id,
            actor.Email,
            action,
            EntityType,
            productId.ToString(),
            before is null ? null : AuditJson.Serialize(before),
            after is null ? null : AuditJson.Serialize(after)));
}
