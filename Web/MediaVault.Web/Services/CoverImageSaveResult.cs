namespace MediaVault.Web.Services;

public class CoverImageSaveResult
{
    private CoverImageSaveResult(bool succeeded, string? relativeUrl, string? errorMessage)
    {
        this.Succeeded = succeeded;
        this.RelativeUrl = relativeUrl;
        this.ErrorMessage = errorMessage;
    }

    public bool Succeeded { get; }

    public string? RelativeUrl { get; }

    public string? ErrorMessage { get; }

    public static CoverImageSaveResult Success(string relativeUrl)
        => new(true, relativeUrl, null);

    public static CoverImageSaveResult Failure(string errorMessage)
        => new(false, null, errorMessage);
}
