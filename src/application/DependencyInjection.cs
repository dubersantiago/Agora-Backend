using application.Categories.UseCases;
using application.Products.UseCases;
using application.Users.UseCases;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateCategoryUseCase>();
        services.AddScoped<UpdateCategoryUseCase>();
        services.AddScoped<DeleteCategoryUseCase>();
        services.AddScoped<GetCategoryByIdUseCase>();
        services.AddScoped<ListCategoriesUseCase>();
        services.AddScoped<CreateProductUseCase>();
        services.AddScoped<UpdateProductUseCase>();
        services.AddScoped<DeleteProductUseCase>();
        services.AddScoped<GetProductByIdUseCase>();
        services.AddScoped<ListProductsUseCase>();
        services.AddScoped<RegisterUserUseCase>();
        services.AddScoped<LoginUseCase>();
        services.AddScoped<ChangeUserStatusUseCase>();
        services.AddScoped<ChangeUserRoleUseCase>();
        services.AddScoped<ChangeUserPasswordUseCase>();
        services.AddScoped<ListUsersUseCase>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
