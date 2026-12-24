using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Interfaces;

public interface ICreateBudgetAnalysisHandler
{
    Task<CreateBudgetAnalysisResult> HandleAsync(CreateBudgetAnalysisCommand command, CancellationToken cancellationToken = default);
}
