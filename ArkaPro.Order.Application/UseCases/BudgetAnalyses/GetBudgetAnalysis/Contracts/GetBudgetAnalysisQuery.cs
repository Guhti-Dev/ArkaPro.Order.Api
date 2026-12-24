using ArkaPro.Order.Application.UseCases.BudgetAnalyses.Common;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Contracts;

public sealed record GetBudgetAnalysisQuery(Guid Id, Guid BusinessId);

public sealed record BudgetAnalysisFileDto(string FileName, string ContentType, string Url);

/// <param name="Status">Pending, Processing, Completed ou Failed.</param>
/// <param name="Suggestion">Preenchido quando Completed.</param>
public sealed record GetBudgetAnalysisResult(
    Guid Id,
    string Status,
    string Instruction,
    string? Error,
    BudgetAnalysisSuggestion? Suggestion,
    List<BudgetAnalysisFileDto> Files,
    DateTime CreatedAt);
