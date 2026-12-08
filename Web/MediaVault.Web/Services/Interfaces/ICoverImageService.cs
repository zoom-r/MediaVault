namespace MediaVault.Web.Services.Interfaces;

public interface ICoverImageService
{
    string? ValidateCover(IFormFile file);

    Task<CoverImageSaveResult> SaveCoverAsync(IFormFile file, CancellationToken cancellationToken = default);

    void DeleteCustomCover(string? coverImageUrl);
}
