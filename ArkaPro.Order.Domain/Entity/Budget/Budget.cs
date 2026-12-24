using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

public class Budget
{
    public Guid Id { get; private set; }
    public Guid PublicId { get; private set; }
    public Guid OperationalUnitId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public BudgetStatus Status { get; private set; }
    public DateTime IssueDate { get; private set; }
    public DateTime ValidUntil { get; private set; }
    /// <summary>
    /// Dia em que o orçamento foi aberto (emissão da 1ª versão). Passa de versão para versão:
    /// editar não muda o mês do orçamento. Data de calendário, como <see cref="IssueDate"/>.
    /// </summary>
    public DateTime OpenedAt { get; private set; }
    /// <summary>Dia em que foi aprovado ou recusado (null = sem decisão). Passa de versão para versão.</summary>
    public DateTime? DecisionDate { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal AdditionalAmount { get; private set; }
    public decimal Total { get; private set; }
    public decimal? TotalMaterialCost { get; private set; }
    public bool MaterialCostPassedThrough { get; private set; }
    public decimal Profit { get; private set; }
    public bool ShowAdditionalAmount { get; private set; }
    public bool ShowMaterialValues { get; private set; }
    public Guid? CreatedByStaffId { get; private set; }
    public Guid? UpdatedByStaffId { get; private set; }
    public string? Description { get; private set; }


    // ── Snapshot: o que este orçamento era no momento em que foi gerado ──────
    // Mudar configurações ou cadastros depois não altera orçamentos emitidos.
    // (Logo e frase da empresa são marca da empresa: ficam ao vivo, fora daqui.)

    /// <summary>Validade informada (ex.: 15 + Days). <see cref="ValidUntil"/> é calculado a partir dela.</summary>
    public int? Validity { get; private set; }
    public ValidityUnit? ValidityUnit { get; private set; }

    /// <summary>Forma de pagamento: valor lido conforme <see cref="PaymentType"/>. Nulo em orçamentos antigos.</summary>
    public decimal? Payment { get; private set; }
    public PaymentType? PaymentType { get; private set; }

    /// <summary>% de acréscimo sobre a M.O. que gerou <see cref="AdditionalAmount"/>.</summary>
    public decimal? AdditionalPercent { get; private set; }

    /// <summary>
    /// Termo da divisão usado neste orçamento ("Ambiente", "Etapa"…), gravado na criação.
    /// Null = orçamento sem divisões (lista simples de serviços).
    /// </summary>
    public string? SectionLabel { get; private set; }

    /// <summary>Rodapé das configurações no momento da criação.</summary>
    public string? FooterText { get; private set; }

    /// <summary>Dados da empresa (JSON) no momento da criação. Nulo em orçamentos antigos → lidos ao vivo.</summary>
    public string? BusinessSnapshot { get; private set; }

    /// <summary>Dados do cliente (JSON) no momento da criação. Nulo em orçamentos antigos → lidos ao vivo.</summary>
    public string? ClientSnapshot { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>
    /// Quando true, o cliente final só consegue abrir o link público após
    /// digitar o <see cref="SecureCode"/> de 7 caracteres. Quando false, o
    /// link público é aberto direto pelo PublicId.
    /// </summary>
    public bool EnableLinkApproval { get; private set; }

    /// <summary>
    /// Código de segurança gerado quando <see cref="EnableLinkApproval"/> está
    /// ativo. 7 chars alfanuméricos maiúsculos sem caracteres ambíguos
    /// (sem I/O/0/1/L). Pode ser regenerado se o provedor quiser invalidar
    /// links antigos.
    /// </summary>
    public string? SecureCode { get; private set; }

    /// <summary>
    /// Quando true, o endereço de serviço foi capturado a partir do endereço
    /// principal do cliente. Quando false, o prestador informou um endereço
    /// diferente (obra, ponto de venda, etc.). Em ambos os casos, o registro
    /// em <see cref="ServiceAddresses"/> é um snapshot independente.
    /// </summary>
    public bool ServiceAtClientAddress { get; private set; }

    /// <summary>
    /// Distância em quilômetros entre o endereço da empresa e o endereço de
    /// serviço, calculada via Google Distance Matrix no momento da criação/edição.
    /// Nullable porque (a) orçamentos antigos não têm; (b) o cálculo pode falhar
    /// (sem conexão, endereço inválido, etc.) — falha não bloqueia o save.
    /// Persistir aqui evita re-cálculos e custos extras na API a cada visualização.
    /// </summary>
    public decimal? ServiceDistanceKm { get; private set; }

    public List<BudgetItem> Items { get; private set; } = new();

    /// <summary>
    /// Endereço(s) do serviço — modelado como N:N (junction <see cref="Address.BudgetAddress"/>)
    /// mas atualmente usado como 0..1. Veja <see cref="Address.BudgetAddress"/> para a
    /// justificativa da escolha.
    /// </summary>
    public List<Address.BudgetAddress> ServiceAddresses { get; private set; } = new();

    private Budget() { }

    public static Budget Create(
        Guid operationalUnitId,
        Guid clientId,
        string number,
        BudgetStatus initialStatus,
        DateTime issueDate,
        DateTime validUntil,
        decimal discountAmount,
        decimal additionalAmount,
        string? description,
        List<BudgetItem> items,
        decimal? totalMaterialCost = null,
        bool materialCostPassedThrough = false,
        bool showAdditionalAmount = false,
        bool showMaterialValues = false,
        bool enableLinkApproval = false,
        Guid? createdByStaffId = null,
        Guid? publicId = null,
        DateTime? openedAt = null,
        DateTime? decisionDate = null)
    {
        if (items.Count == 0)
            throw new DomainException("O orçamento deve ter pelo menos um item.");

        if (discountAmount < 0)
            throw new DomainException("O desconto não pode ser negativo.");

        var subTotal = items.Sum(i => i.FinalPrice);  // MO only — materials tracked separately
        var matCost  = totalMaterialCost.HasValue ? Math.Round(totalMaterialCost.Value, 2) : (decimal?)null;

        // When materials are passed through, the client pays them → include in Total.
        // When absorbed, the client does NOT pay materials → exclude from Total.
        var materialInTotal = materialCostPassedThrough ? (matCost ?? 0) : 0m;
        var total = Math.Round(Math.Max(0, subTotal + additionalAmount + materialInTotal - discountAmount), 2);

        // Profit = what the provider keeps after paying for materials.
        // Both modes subtract matCost because the provider always spends it:
        //   Repassar: total includes materials → profit = total - matCost = pure MO revenue.
        //   Absorver: total excludes materials → profit = total - matCost (provider pays from own pocket).
        var profit = Math.Round(Math.Max(0, total - (matCost ?? 0)), 2);

        var budget = new Budget
        {
            Id = Guid.NewGuid(),
            PublicId = publicId ?? Guid.NewGuid(),
            OperationalUnitId = operationalUnitId,
            ClientId = clientId,
            Number = number,
            Status = initialStatus,
            IssueDate = issueDate,
            ValidUntil = validUntil,
            OpenedAt = openedAt ?? issueDate,
            DecisionDate = decisionDate ?? (IsDecision(initialStatus) ? issueDate : null),
            SubTotal = Math.Round(subTotal, 2),
            DiscountAmount = discountAmount,
            AdditionalAmount = additionalAmount,
            Total = total,
            TotalMaterialCost = matCost,
            MaterialCostPassedThrough = materialCostPassedThrough,
            Profit = profit,
            ShowAdditionalAmount = showAdditionalAmount,
            ShowMaterialValues = showMaterialValues,
            Description = description?.Trim(),
            Items = items,
            CreatedAt = DateTime.UtcNow,
            CreatedByStaffId = createdByStaffId,
            EnableLinkApproval = enableLinkApproval,
            SecureCode = enableLinkApproval ? SecureCodeGenerator.Generate() : null,
        };

        foreach (var item in items)
            item.BudgetId = budget.Id;

        return budget;
    }

    public void UpdateStatus(BudgetStatus newStatus)
    {
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Troca o status; aprovar ou recusar grava <see cref="DecisionDate"/> com <paramref name="today"/>
    /// (dia no horário de Brasília, como a emissão).
    /// </summary>
    public void UpdateStatus(BudgetStatus newStatus, DateTime today)
    {
        UpdateStatus(newStatus);
        if (IsDecision(newStatus)) DecisionDate = today;
    }

    private static bool IsDecision(BudgetStatus status) => status is BudgetStatus.Approved or BudgetStatus.Rejected;

    public void MarkAsDeleted()
    {
        Status = BudgetStatus.Deleted;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Ajusta o flag de aprovação online. Quando ativa pela primeira vez,
    /// gera um novo código; quando desativa, zera o código. Não regenera
    /// código se já estiver ativo (mantém o que o cliente já recebeu).
    /// </summary>
    public void SetLinkApproval(bool enable)
    {
        if (enable && !EnableLinkApproval)
        {
            EnableLinkApproval = true;
            SecureCode = SecureCodeGenerator.Generate();
        }
        else if (!enable && EnableLinkApproval)
        {
            EnableLinkApproval = false;
            SecureCode = null;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Gera um novo SecureCode (invalida o anterior). Só faz sentido com EnableLinkApproval=true.</summary>
    public void RegenerateSecureCode()
    {
        if (!EnableLinkApproval)
            throw new DomainException("Habilite a aprovação por link antes de regenerar o código.");
        SecureCode = SecureCodeGenerator.Generate();
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Restaura um SecureCode pré-existente — usado no fluxo de "edição cria
    /// nova versão" pra preservar o código que o cliente já recebeu, em vez
    /// de gerar um novo que invalidaria o link.
    /// </summary>
    /// <summary>Validade e forma de pagamento deste orçamento (snapshot das condições).</summary>
    public void SetCommercialTerms(int validity, ValidityUnit validityUnit, decimal? payment, PaymentType? paymentType)
    {
        CommercialTermsRules.ValidateValidity(validity);
        if (payment.HasValue != paymentType.HasValue)
            throw new DomainException("Informe o valor e o tipo da forma de pagamento.");
        if (payment.HasValue)
            CommercialTermsRules.ValidatePayment(payment.Value, paymentType!.Value, Total);

        Validity     = validity;
        ValidityUnit = validityUnit;
        Payment      = payment;
        PaymentType  = paymentType;
    }

    public void SetAdditionalPercent(decimal? percent)
    {
        if (percent < 0)
            throw new DomainException("O acréscimo não pode ser negativo.");
        AdditionalPercent = percent.HasValue ? Math.Round(percent.Value, 2) : null;
    }

    /// <summary>Termo da divisão (snapshot); null deixa o orçamento sem divisões.</summary>
    public void SetSectionLabel(string? label)
        => SectionLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim();

    /// <summary>Rodapé e dados de empresa/cliente congelados neste orçamento.</summary>
    public void SetSnapshots(string? footerText, string? businessSnapshot, string? clientSnapshot)
    {
        FooterText       = string.IsNullOrWhiteSpace(footerText) ? null : footerText.Trim();
        BusinessSnapshot = businessSnapshot;
        ClientSnapshot   = clientSnapshot;
    }

    public void RestoreSecureCode(string code)
    {
        if (!EnableLinkApproval)
            throw new DomainException("Não é possível restaurar código sem aprovação por link ativa.");
        SecureCode = code;
    }

    /// <summary>
    /// Define o endereço de serviço. Sempre substitui qualquer endereço anterior
    /// (modelo 0..1 do domínio). A <paramref name="address"/> deve ser uma
    /// instância nova (snapshot) — quem chama é responsável pela cópia.
    /// </summary>
    public void SetServiceAddress(Address.Address address, bool atClientAddress)
    {
        ServiceAddresses.Clear();
        ServiceAddresses.Add(Address.BudgetAddress.Create(Id, address));
        ServiceAtClientAddress = atClientAddress;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearServiceAddress()
    {
        ServiceAddresses.Clear();
        ServiceAtClientAddress = false;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Persiste a distância calculada (km). Aceita null pra limpar valores
    /// antigos quando a empresa/serviço perde o endereço de referência.
    /// </summary>
    public void SetServiceDistanceKm(decimal? km)
    {
        ServiceDistanceKm = km.HasValue ? Math.Round(km.Value, 2) : null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
        Guid clientId,
        DateTime issueDate,
        DateTime validUntil,
        decimal discountAmount,
        decimal additionalAmount,
        string? description,
        List<BudgetItem> newItems,
        decimal? totalMaterialCost = null,
        bool materialCostPassedThrough = false,
        bool showAdditionalAmount = false,
        bool showMaterialValues = false)
    {
        if (newItems.Count == 0)
            throw new DomainException("O orçamento deve ter pelo menos um item.");

        if (discountAmount < 0)
            throw new DomainException("O desconto não pode ser negativo.");

        ClientId = clientId;
        IssueDate = issueDate;
        ValidUntil = validUntil;
        DiscountAmount = discountAmount;
        AdditionalAmount = additionalAmount;
        Description = description?.Trim();
        ShowAdditionalAmount = showAdditionalAmount;
        ShowMaterialValues = showMaterialValues;
        MaterialCostPassedThrough = materialCostPassedThrough;

        var subTotal = newItems.Sum(i => i.FinalPrice);
        var matCost  = totalMaterialCost.HasValue ? Math.Round(totalMaterialCost.Value, 2) : (decimal?)null;
        var materialInTotal = materialCostPassedThrough ? (matCost ?? 0) : 0m;
        var total  = Math.Round(Math.Max(0, subTotal + additionalAmount + materialInTotal - discountAmount), 2);
        var profit = Math.Round(Math.Max(0, total - (matCost ?? 0)), 2);

        SubTotal          = Math.Round(subTotal, 2);
        TotalMaterialCost = matCost;
        Total             = total;
        Profit            = profit;

        foreach (var item in Items.ToList())
        {
            item.ClearMaterials();
            Items.Remove(item);
        }
        foreach (var item in newItems)
        {
            item.BudgetId = Id;
            Items.Add(item);
        }

        UpdatedAt = DateTime.UtcNow;
    }
}
