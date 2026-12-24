namespace ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Contracts;

public record ResendBudgetSecureCodeCommand(Guid PublicId);

/// <summary>
/// Resposta do reenvio do código. Devolvemos o email mascarado (ex: "j***@gmail.com")
/// pra UI confirmar pro usuário sem expor o endereço completo no DOM.
/// Quando <see cref="Sent"/> é false, <see cref="Reason"/> explica o motivo
/// (cliente sem email, orçamento sem link de aprovação, etc.).
/// </summary>
public record ResendBudgetSecureCodeResult(
    bool Sent,
    string? MaskedEmail,
    string? Reason);
