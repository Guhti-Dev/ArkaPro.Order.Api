namespace ArkaPro.Order.Domain.Entity.Address;

/// <summary>
/// Junction Budget ↔ Address. Modela "o endereço onde o serviço será
/// executado", que pode coincidir com o endereço do cliente ou ser um local
/// diferente (obra, ponto de venda, etc.).
///
/// Política: a <see cref="Address"/> aqui é sempre um SNAPSHOT — cópia criada
/// exclusivamente para o orçamento, mesmo quando o prestador marca "no
/// endereço do cliente". Isso evita que orçamentos antigos "mudem de local"
/// quando o cliente atualiza seu cadastro depois.
///
/// Apesar de ser um N:N (PK composta), o domínio expõe como 0..1 — cada
/// orçamento tem no máximo um endereço de serviço. A modelagem N:N existe
/// para deixar espaço futuro para múltiplos endereços (ex.: serviços de
/// mudança com origem e destino) sem precisar de nova migration.
/// </summary>
public class BudgetAddress
{
    public Guid BudgetId  { get; private set; }
    public Guid AddressId { get; private set; }
    public Address? Address { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BudgetAddress() { }

    public static BudgetAddress Create(Guid budgetId, Address address)
    {
        return new BudgetAddress
        {
            BudgetId  = budgetId,
            AddressId = address.Id,
            Address   = address,
            CreatedAt = DateTime.UtcNow,
        };
    }
}
