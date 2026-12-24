namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>Como ler o valor da forma de pagamento.</summary>
public enum PaymentType
{
    /// <summary>% de entrada; o restante é pago na conclusão (100 = à vista).</summary>
    Percentage,
    /// <summary>Número de parcelas iguais, sem juros (1 = à vista).</summary>
    Installments,
    /// <summary>Sinal em R$; o restante é pago na conclusão.</summary>
    DownPayment
}
