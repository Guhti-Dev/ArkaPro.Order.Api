using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>Regras de validade e forma de pagamento (padrão da empresa e de cada orçamento).</summary>
public static class CommercialTermsRules
{
    public const int MaxInstallments = 48;
    public const int MaxValidity     = 999;

    public static void ValidateValidity(int validity)
    {
        if (validity is < 1 or > MaxValidity)
            throw new DomainException($"A validade deve estar entre 1 e {MaxValidity}.");
    }

    /// <param name="total">Total do orçamento, quando conhecido — o sinal não pode passar dele.</param>
    public static void ValidatePayment(decimal payment, PaymentType type, decimal? total = null)
    {
        switch (type)
        {
            case PaymentType.Percentage when payment is < 1 or > 100:
                throw new DomainException("O percentual de entrada deve estar entre 1% e 100%.");
            case PaymentType.Installments when payment != Math.Floor(payment) || payment is < 1 or > MaxInstallments:
                throw new DomainException($"O número de parcelas deve ser inteiro, entre 1 e {MaxInstallments}.");
            case PaymentType.DownPayment when payment < 0:
                throw new DomainException("O sinal não pode ser negativo.");
            case PaymentType.DownPayment when total.HasValue && payment > total.Value:
                throw new DomainException("O sinal não pode ser maior que o total do orçamento.");
        }
    }
}
