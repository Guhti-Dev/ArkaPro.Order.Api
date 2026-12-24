using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Contracts;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Handlers;

public class UploadServiceImageHandler : IUploadServiceImageHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IStorageService _storage;
    private readonly IServiceRepository _repo;
    private readonly IUnitOfWork _uow;

    public UploadServiceImageHandler(IBusinessDirectory units, 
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

    public async Task<UploadServiceImageResult> HandleAsync(
        UploadServiceImageCommand cmd,
        CancellationToken cancellationToken = default)
    {
        var service = await _repo.GetByIdAsync(cmd.ServiceId, cancellationToken);
        if (service is null || !await _units.OperationalUnitBelongsToBusinessAsync(service.OperationalUnitId, cmd.BusinessId, cancellationToken))
            throw new NotFoundException("Serviço não encontrado.");

        // Lê os bytes uma vez: valida o formato pelo conteúdo real e envia o mesmo buffer.
        using var buffer = new MemoryStream();
        await cmd.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        var format = ImageFormatDetector.Detect(bytes)
            ?? throw new DomainException("Formato não suportado. Use PNG, JPG ou WebP.");

        var newKey      = ServiceImageKey.Create(cmd.BusinessId, service.Id, format.Extension);
        var previousKey = service.ImageUrl;

        await _storage.UploadAsync(new MemoryStream(bytes), newKey, format.ContentType, cancellationToken);

        try
        {
            service.SetImage(newKey);
            await _uow.CommitAsync(cancellationToken);
        }
        catch
        {
            // Sem registro no banco, o objeto novo vira órfão: remove antes de propagar o erro.
            await _storage.DeleteAsync(newKey, cancellationToken);
            throw;
        }

        await _invalidator.ServiceImageChangedAsync(cmd.BusinessId, cancellationToken);

        // Só apaga a imagem anterior depois que o banco já aponta para a nova.
        if (!string.IsNullOrWhiteSpace(previousKey) && previousKey != newKey)
            await _storage.DeleteAsync(previousKey, cancellationToken);

        return new UploadServiceImageResult(_storage.GetUrl(newKey));
    }
}
