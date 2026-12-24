using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>
/// Condições comerciais padrão da empresa (1 por empresa). Pré-preenchem a seção
/// "Condições" do novo orçamento; cada orçamento guarda a sua cópia.
/// </summary>
public class CommercialTerms
{
    public const int NotesMaxLength = 2000;

    public Guid Id { get; private set; }
    public Guid BusinessId { get; private set; }

    public int Validity { get; private set; } = 10;
    public ValidityUnit ValidityUnit { get; private set; } = ValidityUnit.Days;

    /// <summary>Valor da forma de pagamento, lido conforme <see cref="PaymentType"/>.</summary>
    public decimal Payment { get; private set; } = 50;
    public PaymentType PaymentType { get; private set; } = PaymentType.Percentage;

    /// <summary>Observação padrão do orçamento.</summary>
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CommercialTerms() { }

    public static CommercialTerms Create(Guid businessId) => new()
    {
        Id         = Guid.NewGuid(),
        BusinessId = businessId,
        CreatedAt  = DateTime.UtcNow,
    };

    public void Update(int validity, ValidityUnit validityUnit, decimal payment, PaymentType paymentType, string? notes)
    {
        CommercialTermsRules.ValidateValidity(validity);
        CommercialTermsRules.ValidatePayment(payment, paymentType);

        var text = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (text?.Length > NotesMaxLength)
            throw new DomainException($"A observação deve ter no máximo {NotesMaxLength} caracteres.");

        Validity     = validity;
        ValidityUnit = validityUnit;
        Payment      = payment;
        PaymentType  = paymentType;
        Notes        = text;
        UpdatedAt    = DateTime.UtcNow;
    }
}
