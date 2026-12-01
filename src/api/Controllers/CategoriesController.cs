using System.Text.Json;
using api.Contracts.Categories;
using application.Categories.Commands;
using application.Categories.Dtos;
using application.Categories.UseCases;
using application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(
    CreateCategoryUseCase createCategory,
    UpdateCategoryUseCase updateCategory,
    DeleteCategoryUseCase deleteCategory,
    GetCategoryByIdUseCase getCategoryById,
    ListCategoriesUseCase listCategories) : ControllerBase
{
    /// <summary>Lista las categorías; con <paramref name="isActive"/> filtra por estado.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var categories = await listCategories.ExecuteAsync(isActive, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CategoryResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await getCategoryById.ExecuteAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CategoryResponse>> Create(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateCategoryCommand(request.Name ?? string.Empty, request.Description);
        var result = await createCategory.ExecuteAsync(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToProblem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CategoryResponse>> Update(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCategoryCommand(id, request.Name ?? string.Empty, request.Description, request.IsActive);
        var result = await updateCategory.ExecuteAsync(command, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await deleteCategory.ExecuteAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Convierte el error de un caso de uso en ProblemDetails (D-06).</summary>
    private ActionResult ToProblem(Error error) => error.Type switch
    {
        // Vía ModelState para que ProblemDetailsFactory complete type y traceId, igual que los 400 de MVC.
        ErrorType.Validation => ValidationProblem(ToModelState(error.ValidationErrors)),
        ErrorType.NotFound => Problem(detail: error.Message, statusCode: StatusCodes.Status404NotFound),
        ErrorType.Conflict => Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Tipo de error no soportado."),
    };

    private static ModelStateDictionary ToModelState(IReadOnlyDictionary<string, string[]>? errors)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in errors ?? new Dictionary<string, string[]>())
        {
            foreach (var message in messages)
            {
                // Claves en camelCase como el resto del JSON: "Name" → "name" (D-16).
                modelState.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(field), message);
            }
        }

        return modelState;
    }
}
