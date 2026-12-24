using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ServiceEntity = ArkaPro.Order.Domain.Entity.Service.Service;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Preço e descrição do serviço num item de orçamento, conforme as configurações:
/// quando não é permitido alterar, vale sempre o cadastro do serviço (regra do
/// servidor, não só da tela).
/// </summary>
public static class BudgetServiceRules
{
    public static decimal UnitPrice(BudgetSettings settings, decimal? informed, ServiceEntity service)
    {
        var price = Math.Round(settings.AllowServicePriceChange ? informed ?? service.Price : service.Price, 2);
        if (price < 0)
            throw new DomainException("O valor do serviço não pode ser negativo.");
        return price;
    }

    public static string? Description(BudgetSettings settings, string? informed, ServiceEntity service)
        => settings.AllowServiceDescriptionChange ? informed : service.Description;
}
