namespace ArkaPro.Order.Application.Interfaces;

/// <summary>Falha ao falar com outro serviço do domínio (fora do ar, timeout, resposta inesperada).</summary>
public sealed class PeerServiceException(string service, string message, Exception? inner = null)
    : Exception($"{service}: {message}", inner)
{
    public string Service { get; } = service;
}

/// <summary>Uma tabela apagada (ou contada, na prévia) por este serviço na exclusão de empresa.</summary>
public sealed record PeerPurgeStep(string Table, string Label, int Rows);

/// <summary>Resultado da exclusão de empresa: linhas por tabela e arquivos que o Business apaga no storage.</summary>
public sealed record PeerPurgeResult(List<PeerPurgeStep> Steps, List<string> FileKeys);

/// <summary>Pedido de exclusão vindo do Business (que monta o escopo: unidades e usuários exclusivos da empresa).</summary>
public sealed record PeerPurgeRequest(Guid BusinessId, List<Guid> OperationalUnitIds, List<Guid> UserIds, bool Execute);
