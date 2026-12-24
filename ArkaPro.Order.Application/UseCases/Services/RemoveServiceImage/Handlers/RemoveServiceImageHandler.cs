using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Contracts;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Handlers;

public class RemoveServiceImageHandler : IRemoveServiceImageHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IStorageService _storage;
    private readonly IServiceRepository _repo;
    private readonly IUnitOfWork _uow;

    public RemoveServiceImageHandler(IBusinessDirectory units, 
        IStorageService storage,
        IServiceRepository repo,
        IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _units = units;
        _storage = storage;
        _repo    = repo;
        _uow     = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(RemoveServiceImageCommand cmd, CancellationToken cancellationToken = default)
    {
        var service = await _repo.GetByIdAsync(cmd.ServiceId, cancellationToken);
        if (service is null || !await _units.OperationalUnitBelongsToBusinessAsync(service.OperationalUnitId, cmd.BusinessId, cancellationToken))
            throw new NotFoundException("Serviço não encontrado.");

        var key = service.ImageUrl;
        if (string.IsNullOrWhiteSpace(key)) return;

        // Remove a referência primeiro: se o storage falhar, o banco não aponta para um arquivo já apagado.
        service.SetImage(null);
        await _uow.CommitAsync(cancellationToken);
        await _invalidator.ServiceImageChangedAsync(cmd.BusinessId, cancellationToken);

        await _storage.DeleteAsync(key, cancellationToken);
    }
}
