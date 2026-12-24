using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Handlers;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Handlers;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Handlers;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Handlers;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Handlers;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Handlers;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Handlers;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Handlers;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Handlers;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Handlers;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Handlers;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Handlers;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Handlers;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Interfaces;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Handlers;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Interfaces;


namespace ArkaPro.Order.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICreateBudgetAnalysisHandler, CreateBudgetAnalysisHandler>();
        services.AddScoped<IGetBudgetAnalysisHandler, GetBudgetAnalysisHandler>();
        services.AddScoped<ICreateCategoryHandler, CreateCategoryHandler>();
        services.AddScoped<IGetCategoriesHandler, GetCategoriesHandler>();
        services.AddScoped<IGetCategoryByIdHandler, GetCategoryByIdHandler>();
        services.AddScoped<IUpdateCategoryHandler, UpdateCategoryHandler>();
        services.AddScoped<IDeleteCategoryHandler, DeleteCategoryHandler>();
        services.AddScoped<ICreateServiceHandler, CreateServiceHandler>();
        services.AddScoped<IGetServicesHandler, GetServicesHandler>();
        services.AddScoped<IGetServiceByIdHandler, GetServiceByIdHandler>();
        services.AddScoped<IUpdateServiceHandler, UpdateServiceHandler>();
        services.AddScoped<IDeactivateServiceHandler, DeactivateServiceHandler>();
        services.AddScoped<IUploadServiceImageHandler, UploadServiceImageHandler>();
        services.AddScoped<IRemoveServiceImageHandler, RemoveServiceImageHandler>();
        services.AddScoped<IGetUnitOfMeasuresHandler, GetUnitOfMeasuresHandler>();
        services.AddScoped<ICreateBudgetHandler, CreateBudgetHandler>();
        services.AddScoped<IGetBudgetsHandler, GetBudgetsHandler>();
        services.AddScoped<IGetBudgetByIdHandler, GetBudgetByIdHandler>();
        services.AddScoped<IUpdateBudgetHandler, UpdateBudgetHandler>();
        services.AddScoped<IUpdateBudgetPublicStatusHandler, UpdateBudgetPublicStatusHandler>();
        services.AddScoped<IGetBudgetPublicPreflightHandler, GetBudgetPublicPreflightHandler>();
        services.AddScoped<IUpdateBudgetStatusHandler, UpdateBudgetStatusHandler>();
        services.AddScoped<ISendBudgetByEmailHandler, SendBudgetByEmailHandler>();
        services.AddScoped<IResendBudgetSecureCodeHandler, ResendBudgetSecureCodeHandler>();
        services.AddScoped<ICalculateBudgetDistanceHandler, CalculateBudgetDistanceHandler>();
        services.AddScoped<IDeleteBudgetHandler, DeleteBudgetHandler>();
        services.AddScoped<IGetDashboardSummaryHandler, GetDashboardSummaryHandler>();
        services.AddScoped<IGetReportsDataHandler, GetReportsDataHandler>();

        // Configurações do orçamento + condições comerciais
        services.AddScoped<IGetBudgetSettingsHandler, GetBudgetSettingsHandler>();
        services.AddScoped<IUpsertBudgetSettingsHandler, UpsertBudgetSettingsHandler>();

        // Divisões do orçamento (ambientes, seções…)
        services.AddScoped<IGetBudgetSectionsHandler, GetBudgetSectionsHandler>();
        services.AddScoped<IRenameBudgetSectionHandler, RenameBudgetSectionHandler>();
        services.AddScoped<IDeleteBudgetSectionHandler, DeleteBudgetSectionHandler>();

        // Cache: chaves e invalidação (a implementação do ICacheService vem da Infrastructure)
        services.AddSingleton<ArkaPro.Order.Application.Caching.CacheKeys>();
        services.AddSingleton<ArkaPro.Order.Application.Caching.ICacheInvalidator, ArkaPro.Order.Application.Caching.CacheInvalidator>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
