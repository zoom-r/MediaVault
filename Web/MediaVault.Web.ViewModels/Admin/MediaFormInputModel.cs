using System.ComponentModel.DataAnnotations;
using MediaVault.Common;
using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Admin;

public class MediaFormInputModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required]
    [Display(Name = "Media Type")]
    public string MediaType { get; set; } = EntityValidationConstants.MediaItem.PrintDiscriminatorValue;

    [Required]
    [StringLength(
        EntityValidationConstants.MediaItem.TitleMaxLength,
        MinimumLength = EntityValidationConstants.MediaItem.TitleMinLength)]
    public string Title { get; set; } = null!;

    [Required]
    [StringLength(
        EntityValidationConstants.MediaItem.CreatorMaxLength,
        MinimumLength = EntityValidationConstants.MediaItem.CreatorMinLength)]
    public string Creator { get; set; } = null!;

    [Required]
    [StringLength(
        EntityValidationConstants.MediaItem.GenreMaxLength,
        MinimumLength = EntityValidationConstants.MediaItem.GenreMinLength)]
    public string Genre { get; set; } = null!;

    [Range(
        EntityValidationConstants.MediaItem.ReleaseYearMin,
        EntityValidationConstants.MediaItem.ReleaseYearMax)]
    [Display(Name = "Release Year")]
    public int ReleaseYear { get; set; } = DateTime.UtcNow.Year;

    [Required]
    [StringLength(
        EntityValidationConstants.MediaItem.DescriptionMaxLength,
        MinimumLength = EntityValidationConstants.MediaItem.DescriptionMinLength)]
    public string Description { get; set; } = null!;

    [StringLength(EntityValidationConstants.MediaItem.CoverImageUrlMaxLength)]
    [Display(Name = "Cover Image URL")]
    public string? CoverImageUrl { get; set; }

    // Print subtype fields
    [Display(Name = "Print Format")]
    public PrintFormat? PrintFormat { get; set; }

    [StringLength(EntityValidationConstants.PrintMedia.IsbnMaxLength)]
    public string? ISBN { get; set; }

    [StringLength(
        EntityValidationConstants.PrintMedia.PublisherMaxLength,
        MinimumLength = EntityValidationConstants.PrintMedia.PublisherMinLength)]
    public string? Publisher { get; set; }

    [Range(
        EntityValidationConstants.PrintMedia.PageCountMin,
        EntityValidationConstants.PrintMedia.PageCountMax)]
    [Display(Name = "Page Count")]
    public int? PageCount { get; set; }

    [StringLength(EntityValidationConstants.PrintMedia.EditionMaxLength)]
    public string? Edition { get; set; }

    // Music subtype fields
    [Display(Name = "Music Format")]
    public MusicFormat? MusicFormat { get; set; }

    [StringLength(
        EntityValidationConstants.MusicMedia.RecordLabelMaxLength,
        MinimumLength = EntityValidationConstants.MusicMedia.RecordLabelMinLength)]
    [Display(Name = "Record Label")]
    public string? RecordLabel { get; set; }

    [Range(
        EntityValidationConstants.MusicMedia.TrackCountMin,
        EntityValidationConstants.MusicMedia.TrackCountMax)]
    [Display(Name = "Track Count")]
    public int? TrackCount { get; set; }

    [Range(
        EntityValidationConstants.MusicMedia.DurationMinutesMin,
        EntityValidationConstants.MusicMedia.DurationMinutesMax)]
    [Display(Name = "Duration (Minutes)")]
    public int? DurationMinutes { get; set; }

    [StringLength(EntityValidationConstants.MusicMedia.CatalogNumberMaxLength)]
    [Display(Name = "Catalog Number")]
    public string? CatalogNumber { get; set; }

    // Video subtype fields
    [Display(Name = "Video Format")]
    public VideoFormat? VideoFormat { get; set; }

    [StringLength(
        EntityValidationConstants.VideoMedia.StudioMaxLength,
        MinimumLength = EntityValidationConstants.VideoMedia.StudioMinLength)]
    public string? Studio { get; set; }

    [Range(
        EntityValidationConstants.VideoMedia.RuntimeMinutesMin,
        EntityValidationConstants.VideoMedia.RuntimeMinutesMax)]
    [Display(Name = "Runtime (Minutes)")]
    public int? RuntimeMinutes { get; set; }

    [Display(Name = "Is Series")]
    public bool IsSeries { get; set; }

    [Range(
        EntityValidationConstants.VideoMedia.SeasonNumberMin,
        EntityValidationConstants.VideoMedia.SeasonNumberMax)]
    [Display(Name = "Season Number")]
    public int? SeasonNumber { get; set; }

    [StringLength(EntityValidationConstants.VideoMedia.RegionCodeMaxLength)]
    [Display(Name = "Region Code")]
    public string? RegionCode { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(this.CoverImageUrl))
        {
            string trimmedUrl = this.CoverImageUrl.Trim();
            bool isSafeLocal = trimmedUrl.StartsWith('/') && !trimmedUrl.StartsWith("//");
            bool isSafeHttp = Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

            if (!isSafeLocal && !isSafeHttp)
            {
                yield return new ValidationResult(
                    "Cover image URL must be a relative path starting with '/' or an http(s) URL.",
                    [nameof(this.CoverImageUrl)]);
            }
        }

        switch (this.MediaType)
        {
            case EntityValidationConstants.MediaItem.PrintDiscriminatorValue:
                if (!this.PrintFormat.HasValue)
                {
                    yield return new ValidationResult("Print format is required.", [nameof(this.PrintFormat)]);
                }

                if (string.IsNullOrWhiteSpace(this.Publisher))
                {
                    yield return new ValidationResult("Publisher is required.", [nameof(this.Publisher)]);
                }

                if (!this.PageCount.HasValue)
                {
                    yield return new ValidationResult("Page count is required.", [nameof(this.PageCount)]);
                }
                break;

            case EntityValidationConstants.MediaItem.MusicDiscriminatorValue:
                if (!this.MusicFormat.HasValue)
                {
                    yield return new ValidationResult("Music format is required.", [nameof(this.MusicFormat)]);
                }

                if (string.IsNullOrWhiteSpace(this.RecordLabel))
                {
                    yield return new ValidationResult("Record label is required.", [nameof(this.RecordLabel)]);
                }

                if (!this.TrackCount.HasValue)
                {
                    yield return new ValidationResult("Track count is required.", [nameof(this.TrackCount)]);
                }

                if (!this.DurationMinutes.HasValue)
                {
                    yield return new ValidationResult("Duration is required.", [nameof(this.DurationMinutes)]);
                }
                break;

            case EntityValidationConstants.MediaItem.VideoDiscriminatorValue:
                if (!this.VideoFormat.HasValue)
                {
                    yield return new ValidationResult("Video format is required.", [nameof(this.VideoFormat)]);
                }

                if (string.IsNullOrWhiteSpace(this.Studio))
                {
                    yield return new ValidationResult("Studio is required.", [nameof(this.Studio)]);
                }

                if (!this.RuntimeMinutes.HasValue)
                {
                    yield return new ValidationResult("Runtime is required.", [nameof(this.RuntimeMinutes)]);
                }

                if (this.IsSeries && !this.SeasonNumber.HasValue)
                {
                    yield return new ValidationResult(
                        "Season number is required for a series.",
                        [nameof(this.SeasonNumber)]);
                }
                break;

            default:
                yield return new ValidationResult("Invalid media type.", [nameof(this.MediaType)]);
                break;
        }
    }
}
