namespace ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Contracts;

/// <summary>
/// Envia o PDF do orçamento por email pro cliente. O PDF é gerado no front
/// (jsPDF) e chega aqui como base64 — assim a gente reusa o mesmo motor
/// visual sem ter que reimplementar a renderização no backend.
/// </summary>
public record SendBudgetByEmailCommand(
    Guid BudgetId,
    Guid BusinessId,
    string RecipientEmail,
    string PdfBase64,
    string FileName,
    string? CustomMessage
);

public record SendBudgetByEmailBody(
    string RecipientEmail,
    string PdfBase64,
    string FileName,
    string? CustomMessage
);

/// <param name="Queued">
/// true: o provedor não aceitou agora e o e-mail ficou na fila — a notification-api
/// tenta de novo sozinha. false: enviado.
/// </param>
public record SendBudgetByEmailResult(string SentTo, bool Queued);
