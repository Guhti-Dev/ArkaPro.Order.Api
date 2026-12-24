namespace ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Contracts;

public record GetReportsDataQuery(Guid OperationalUnitId, Guid BusinessId);

public record GetReportsDataResult(
    List<BudgetByDateDto> BudgetsByDate,
    List<TopServiceDto> TopServices,
    List<ApprovedVolumeByMonthDto> ApprovedVolumeByMonth,
    List<StatusDistributionDto> StatusDistribution
);

public record BudgetByDateDto(string Date, int Count);
public record TopServiceDto(string ServiceName, int Count);
public record ApprovedVolumeByMonthDto(string Month, decimal Total);
public record StatusDistributionDto(string Status, int Count);
