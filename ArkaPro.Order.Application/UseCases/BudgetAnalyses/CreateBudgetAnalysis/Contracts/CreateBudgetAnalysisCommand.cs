namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Contracts;

public sealed record BudgetAnalysisUpload(string FileName, string ContentType, byte[] Data);

public sealed record CreateBudgetAnalysisCommand(
    Guid BusinessId,
    Guid OperationalUnitId,
    Guid? UserId,
    string Instruction,
    List<BudgetAnalysisUpload> Files);

/// <param name="Reused">true = mesmo pedido já analisado: devolve a análise pronta, sem nova cobrança.</param>
public sealed record CreateBudgetAnalysisResult(Guid Id, string Status, bool Reused);
