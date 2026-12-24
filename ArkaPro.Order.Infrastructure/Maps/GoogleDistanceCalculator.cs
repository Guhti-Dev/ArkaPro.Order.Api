using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Infrastructure.Settings;

namespace ArkaPro.Order.Infrastructure.Maps;

/// <summary>
/// Distância de carro entre dois endereços pela Routes API (Compute Route Matrix).
///
/// Substitui a Distance Matrix API (Legacy): o Google não permite mais ativá-la em
/// projetos novos ("You're calling a legacy API, which is not enabled for your
/// project" / LegacyApiNotActivatedMapError). Mesma regra de antes: carro, sem
/// trânsito ao vivo (TRAFFIC_UNAWARE — SKU Essentials, o mais barato).
/// Ver https://developers.google.com/maps/documentation/routes/compute_route_matrix
///
/// Falhas (sem rede, sem rota, chave sem permissão) devolvem null e são logadas
/// com o motivo do Google, para o caller mostrar mensagem amigável.
/// </summary>
public class GoogleDistanceCalculator : IDistanceCalculator
{
    /// <summary>Só os campos usados (o Routes API exige field mask; "status" é obrigatório).</summary>
    private const string FieldMask = "originIndex,destinationIndex,status,condition,distanceMeters,duration";

    private readonly HttpClient _http;
    private readonly GoogleMapsSettings _settings;
    private readonly ILogger<GoogleDistanceCalculator> _logger;

    public GoogleDistanceCalculator(
        HttpClient http,
        IOptions<GoogleMapsSettings> settings,
        ILogger<GoogleDistanceCalculator> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _logger   = logger;
    }

    public async Task<DistanceResult?> CalculateAsync(
        string originAddress,
        string destinationAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(originAddress) || string.IsNullOrWhiteSpace(destinationAddress))
            return null;
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            _logger.LogWarning("GoogleMaps.ApiKey ausente — distância não pode ser calculada.");
            return null;
        }

        var url = $"{_settings.RoutesBaseUrl.TrimEnd('/')}/distanceMatrix/v2:computeRouteMatrix";
        var body = new RouteMatrixRequest(
            Origins:           [new MatrixWaypoint(new Waypoint(originAddress))],
            Destinations:      [new MatrixWaypoint(new Waypoint(destinationAddress))],
            TravelMode:        "DRIVE",
            RoutingPreference: "TRAFFIC_UNAWARE",
            LanguageCode:      "pt-BR",
            RegionCode:        "BR",
            Units:             "METRIC");

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body, options: JsonOpts),
        };
        request.Headers.Add("X-Goog-Api-Key", _settings.ApiKey);
        request.Headers.Add("X-Goog-FieldMask", FieldMask);

        _logger.LogInformation("Routes computeRouteMatrix: {Origin} → {Destination}", originAddress, destinationAddress);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // Ex.: 403 PERMISSION_DENIED — Routes API não ativada no projeto, chave sem permissão
                // para a Routes API (restrição de API) ou projeto sem faturamento.
                var (status, reason, message) = ReadError(raw);
                _logger.LogWarning("Routes API respondeu {Http} {Status} ({Reason}): {Message}",
                    (int)response.StatusCode, status, reason, message);
                return null;
            }

            var element = TryParse<List<MatrixElement>>(raw)?.FirstOrDefault();
            if (element is null || element.Condition != "ROUTE_EXISTS" || element.DistanceMeters is null)
            {
                _logger.LogWarning("Routes API sem rota válida (condition={Condition}, status={Status})",
                    element?.Condition ?? "null", element?.Status?.Message);
                return null;
            }

            // distanceMeters em metros → km com 2 casas; duration vem como "1234s"
            var km = decimal.Round(element.DistanceMeters.Value / 1000m, 2);
            return new DistanceResult(km, ParseMinutes(element.Duration));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Falha ao consultar a Routes API.");
            return null;
        }
    }

    /// <summary>
    /// Erro do Google: este endpoint pode devolvê-lo como objeto <c>{"error":…}</c> ou dentro
    /// de uma lista <c>[{"error":…}]</c>. Extrai status, motivo (ErrorInfo.reason) e mensagem.
    /// </summary>
    private static (string? Status, string? Reason, string Message) ReadError(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0) root = root[0];
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("error", out var error))
                return (null, null, Truncate(raw));

            string? Str(JsonElement e, string name) =>
                e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

            string? reason = null;
            if (error.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array)
                reason = details.EnumerateArray().Select(d => Str(d, "reason")).FirstOrDefault(r => r is not null);

            return (Str(error, "status"), reason, Str(error, "message") ?? Truncate(raw));
        }
        catch (JsonException)
        {
            return (null, null, Truncate(raw));
        }
    }

    private static string Truncate(string raw) => raw.Length > 500 ? raw[..500] : raw;

    /// <summary>"1234s" (ou "3.5s") → minutos arredondados.</summary>
    private static int? ParseMinutes(string? duration)
    {
        if (string.IsNullOrWhiteSpace(duration) || !duration.EndsWith('s')) return null;
        return double.TryParse(duration[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            ? (int)Math.Round(seconds / 60.0)
            : null;
    }

    private T? TryParse<T>(string raw)
    {
        try { return JsonSerializer.Deserialize<T>(raw, JsonOpts); }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Resposta inesperada da Routes API: {Raw}", Truncate(raw));
            return default;
        }
    }

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // ── Contrato da Routes API (subset usado) ────────────────────────────────

    private sealed record RouteMatrixRequest(
        List<MatrixWaypoint> Origins,
        List<MatrixWaypoint> Destinations,
        string TravelMode,
        string RoutingPreference,
        string LanguageCode,
        string RegionCode,
        string Units);

    private sealed record MatrixWaypoint(Waypoint Waypoint);

    /// <summary>Endereço em texto (o Google geocodifica). Também aceitaria location/placeId.</summary>
    private sealed record Waypoint(string Address);

    private sealed record MatrixElement(
        int? OriginIndex,
        int? DestinationIndex,
        RpcStatus? Status,
        string? Condition,
        long? DistanceMeters,
        string? Duration);

    private sealed record RpcStatus(int? Code, string? Message);

}
