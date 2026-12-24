using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Interfaces;

public interface IGetBudgetAnalysisHandler
{
    Task<GetBudgetAnalysisResult> HandleAsync(GetBudgetAnalysisQuery query, CancellationToken cancellationToken = default);
}
