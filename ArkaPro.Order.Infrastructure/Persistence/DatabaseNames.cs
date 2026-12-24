using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Address;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Entity.UnitOfMeasure;
using ServiceEntity = ArkaPro.Order.Domain.Entity.Service.Service;
using ArkaPro.Order.Infrastructure.Persistence.Import;

namespace ArkaPro.Order.Infrastructure.Persistence;

/// <summary>
/// Mapa único entidade (inglês, API) → banco (pt-BR, MAIÚSCULAS).
///
/// Prefixo só onde acrescenta sentido: CD_ identificador/código, DSC_ texto
/// descritivo, DT_ data. O resto usa o nome direto (NOME, STATUS, TIPO, TOTAL,
/// LUCRO, QUANTIDADE, ATIVO…), já claro dentro da tabela.
///
/// Toda entidade e propriedade mapeada pelo EF PRECISA estar aqui — senão a
/// API não sobe (ver <see cref="Apply"/>). PK/FK/índices seguem a convenção do
/// EF a partir destes nomes (PK_TABELA, FK_TABELA_REF_COLUNA, IX_TABELA_COLUNA).
/// </summary>
public static class DatabaseNames
{
    /// <summary>Colunas de auditoria — mesmo nome em todas as tabelas.</summary>
    private static readonly Dictionary<string, string> Audit = new()
    {
        ["CreatedAt"]        = "DT_CRIACAO",
        ["UpdatedAt"]        = "DT_ATUALIZACAO",
        ["CreatedByUserId"]  = "CD_USUARIO_CRIACAO",
        ["UpdatedByUserId"]  = "CD_USUARIO_ATUALIZACAO",
        ["CreatedByStaffId"] = "CD_COLABORADOR_CRIACAO",
        ["UpdatedByStaffId"] = "CD_COLABORADOR_ATUALIZACAO",
    };

    private static readonly Dictionary<Type, (string Table, Dictionary<string, string> Columns)> Map = new()
    {
        // Cópia do banco principal (uma vez só)
        [typeof(ImportRun)] = ("IMPORTACAO", new()
        {
            ["Name"]       = "NOME",
            ["ImportedAt"] = "DT_IMPORTACAO",
            ["Counts"]     = "CONTAGENS",
        }),

        // ── Endereços de serviço (cópias do orçamento) ──────────────────────
        [typeof(Address)] = ("ENDERECO", new()
        {
            ["Id"]           = "CD_ENDERECO",
            ["PostalCode"]   = "CEP",
            ["PublicPlace"]  = "LOGRADOURO",
            ["Number"]       = "NUMERO",
            ["Complement"]   = "COMPLEMENTO",
            ["Neighborhood"] = "BAIRRO",
            ["City"]         = "CIDADE",
            ["State"]        = "UF",
            ["Country"]      = "PAIS",
        }),
        [typeof(BudgetAddress)] = ("ORCAMENTO_ENDERECO", new()
        {
            ["BudgetId"]  = "CD_ORCAMENTO",
            ["AddressId"] = "CD_ENDERECO",
        }),

        // ── Catálogo de serviços ────────────────────────────────────────────
        [typeof(Category)] = ("CATEGORIA", new()
        {
            ["Id"]                = "CD_CATEGORIA",
            ["OperationalUnitId"] = "CD_UNIDADE_OPERACIONAL",
            ["Name"]              = "NOME",
            ["Description"]       = "DSC_CATEGORIA",
            ["Color"]             = "COR",
            ["Status"]            = "STATUS",
        }),
        [typeof(UnitOfMeasure)] = ("UNIDADE_MEDIDA", new()
        {
            ["Id"]     = "CD_UNIDADE_MEDIDA",
            ["Name"]   = "NOME",
            ["Symbol"] = "SIMBOLO",
        }),
        [typeof(ServiceEntity)] = ("SERVICO", new()
        {
            ["Id"]                = "CD_SERVICO",
            ["OperationalUnitId"] = "CD_UNIDADE_OPERACIONAL",
            ["CategoryId"]        = "CD_CATEGORIA",
            ["UnitOfMeasureId"]   = "CD_UNIDADE_MEDIDA",
            ["Name"]              = "NOME",
            ["Description"]       = "DSC_SERVICO",
            ["Price"]             = "PRECO",
            ["EstimatedDuration"] = "DURACAO_ESTIMADA",
            ["Status"]            = "STATUS",
            ["ImageUrl"]          = "URL_IMAGEM",
        }),

        // ── Orçamentos ──────────────────────────────────────────────────────
        [typeof(Budget)] = ("ORCAMENTO", new()
        {
            ["Id"]                        = "CD_ORCAMENTO",
            ["PublicId"]                  = "CD_PUBLICO",
            ["Number"]                    = "NUMERO",
            ["SecureCode"]                = "CD_SEGURANCA",
            ["Status"]                    = "STATUS",
            ["OperationalUnitId"]         = "CD_UNIDADE_OPERACIONAL",
            ["ClientId"]                  = "CD_CLIENTE",
            ["IssueDate"]                 = "DT_EMISSAO",
            ["OpenedAt"]                  = "DT_ABERTURA",
            ["DecisionDate"]              = "DT_DECISAO",
            ["ValidUntil"]                = "DT_VALIDADE",
            ["SubTotal"]                  = "SUBTOTAL",
            ["DiscountAmount"]            = "DESCONTO",
            ["AdditionalAmount"]          = "ACRESCIMO",
            ["Total"]                     = "TOTAL",
            ["TotalMaterialCost"]         = "CUSTO_MATERIAL",
            ["Profit"]                    = "LUCRO",
            ["Description"]               = "DSC_OBSERVACAO",
            ["Validity"]                  = "VALIDADE",
            ["ValidityUnit"]              = "UNIDADE_VALIDADE",
            ["Payment"]                   = "PAGAMENTO",
            ["PaymentType"]               = "TIPO_PAGAMENTO",
            ["AdditionalPercent"]         = "ACRESCIMO_PERCENTUAL",
            ["FooterText"]                = "DSC_RODAPE",
            ["BusinessSnapshot"]          = "DADOS_EMPRESA",
            ["ClientSnapshot"]            = "DADOS_CLIENTE",
            ["MaterialCostPassedThrough"] = "REPASSA_MATERIAL",
            ["ShowAdditionalAmount"]      = "EXIBE_ACRESCIMO",
            ["ShowMaterialValues"]        = "EXIBE_VALOR_MATERIAL",
            ["EnableLinkApproval"]        = "APROVACAO_LINK",
            ["ServiceAtClientAddress"]    = "SERVICO_ENDERECO_CLIENTE",
            ["ServiceDistanceKm"]         = "DISTANCIA_KM",
            ["SectionLabel"]              = "ROTULO_SESSAO",
        }),
        [typeof(BudgetSettings)] = ("CONFIGURACAO_ORCAMENTO", new()
        {
            ["Id"]                            = "CD_CONFIGURACAO_ORCAMENTO",
            ["BusinessId"]                    = "CD_EMPRESA",
            ["FooterText"]                    = "DSC_RODAPE",
            ["Motto"]                         = "DSC_FRASE",
            ["ShowAdditionalAmount"]          = "EXIBE_ACRESCIMO",
            ["ShowMaterialCost"]              = "EXIBE_CUSTO_MATERIAL",
            ["ShowDiscount"]                  = "EXIBE_DESCONTO",
            ["AllowServicePriceChange"]       = "PERMITE_ALTERAR_PRECO_SERVICO",
            ["AllowServiceDescriptionChange"] = "PERMITE_ALTERAR_DESCRICAO_SERVICO",
            ["UseSections"]                   = "USA_SESSAO",
            ["QuantityDecimals"]              = "CASAS_DECIMAIS_QUANTIDADE",
            ["SectionLabel"]                  = "ROTULO_SESSAO",
        }),
        [typeof(BudgetSection)] = ("ORCAMENTO_SESSAO", new()
        {
            ["Id"]         = "CD_ORCAMENTO_SESSAO",
            ["BusinessId"] = "CD_EMPRESA",
            ["Name"]       = "NOME",
            ["SearchKey"]  = "NOME_BUSCA",
            ["IsGeneral"]  = "GERAL",
        }),
        // Fila de envio dos orçamentos aprovados ao ArkaPro.Financial.Api
        [typeof(FinancialSync)] = ("FINANCEIRO_SINCRONIZACAO", new()
        {
            ["BudgetPublicId"] = "CD_PUBLICO_ORCAMENTO",
            ["Pending"]        = "PENDENTE",
            ["ChangeVersion"]  = "VERSAO",
            ["Attempts"]       = "TENTATIVAS",
            ["NextAttemptAt"]  = "DT_PROXIMA_TENTATIVA",
            ["LastSentAt"]     = "DT_ULTIMO_ENVIO",
            ["LastOutcome"]    = "RESULTADO",
            ["LastError"]      = "DSC_ULTIMO_ERRO",
        }),
        [typeof(CommercialTerms)] = ("CONDICAO_COMERCIAL", new()
        {
            ["Id"]           = "CD_CONDICAO_COMERCIAL",
            ["BusinessId"]   = "CD_EMPRESA",
            ["Validity"]     = "VALIDADE",
            ["ValidityUnit"] = "UNIDADE_VALIDADE",
            ["Payment"]      = "PAGAMENTO",
            ["PaymentType"]  = "TIPO_PAGAMENTO",
            ["Notes"]        = "DSC_OBSERVACAO",
        }),
        [typeof(BudgetItem)] = ("ORCAMENTO_ITEM", new()
        {
            ["Id"]                  = "CD_ORCAMENTO_ITEM",
            ["BudgetId"]            = "CD_ORCAMENTO",
            ["ServiceId"]           = "CD_SERVICO",
            ["ServiceNameSnapshot"] = "NOME_SERVICO",
            ["UnitOfMeasureSymbol"] = "UNIDADE_MEDIDA",
            ["Quantity"]            = "QUANTIDADE",
            ["UnitPrice"]           = "PRECO_UNITARIO",
            ["TotalPrice"]          = "PRECO_TOTAL",
            ["DiscountAmount"]      = "DESCONTO",
            ["AdditionalAmount"]    = "ACRESCIMO",
            ["FinalPrice"]          = "PRECO_FINAL",
            ["Description"]         = "DSC_ITEM",
            ["SortOrder"]           = "ORDEM",
            ["SectionId"]           = "CD_ORCAMENTO_SESSAO",
            ["SectionName"]         = "NOME_SESSAO",
        }),
        [typeof(BudgetItemMaterial)] = ("ORCAMENTO_ITEM_MATERIAL", new()
        {
            ["Id"]                 = "CD_ORCAMENTO_ITEM_MATERIAL",
            ["BudgetItemId"]       = "CD_ORCAMENTO_ITEM",
            ["MaterialId"]         = "CD_MATERIAL",
            ["Name"]               = "NOME",
            ["UnitPrice"]          = "PRECO_UNITARIO",
            ["Quantity"]           = "QUANTIDADE",
            ["TotalPrice"]         = "PRECO_TOTAL",
            ["MaterialSourceType"] = "ORIGEM",
        }),
    };

    /// <summary>
    /// Aplica os nomes do mapa a todas as entidades do modelo. Lança exceção se
    /// alguma entidade ou propriedade não estiver mapeada, para que nenhuma
    /// coluna nova fuja do padrão.
    /// </summary>
    public static void Apply(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            if (!Map.TryGetValue(entity.ClrType, out var names))
                throw new InvalidOperationException(
                    $"Entidade '{entity.ClrType.Name}' sem nome de tabela em {nameof(DatabaseNames)}.");

            entity.SetTableName(names.Table);

            foreach (var property in entity.GetProperties())
            {
                if (!names.Columns.TryGetValue(property.Name, out var column)
                    && !Audit.TryGetValue(property.Name, out column))
                    throw new InvalidOperationException(
                        $"Propriedade '{entity.ClrType.Name}.{property.Name}' sem nome de coluna em {nameof(DatabaseNames)}.");

                property.SetColumnName(column);
            }
        }

        // Restrições: PK_TABELA (convenção do EF), FK_TABELA_COLUNA (a coluna
        // CD_X já diz a tabela referenciada), IX_TABELA_COLUNA e, para índice
        // único composto, UK_TABELA — mantém tudo abaixo do limite do Postgres.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            var table = entity.GetTableName()!;

            foreach (var fk in entity.GetForeignKeys())
                fk.SetConstraintName($"FK_{table}_{string.Join("_", fk.Properties.Select(p => p.GetColumnName()))}");

            foreach (var index in entity.GetIndexes().Where(i => i.IsUnique && i.Properties.Count > 1))
                index.SetDatabaseName($"UK_{table}");

            var names = entity.GetKeys().Select(k => k.GetName())
                .Concat(entity.GetForeignKeys().Select(fk => fk.GetConstraintName()))
                .Concat(entity.GetIndexes().Select(i => i.GetDatabaseName()))
                .Append(table);
            var tooLong = names.FirstOrDefault(n => n is not null && n.Length > MaxIdentifierLength);
            if (tooLong is not null)
                throw new InvalidOperationException(
                    $"Nome '{tooLong}' passa de {MaxIdentifierLength} caracteres (limite do PostgreSQL).");
        }
    }

    private const int MaxIdentifierLength = 63;
}
