namespace MediaVault.Common;

public static class EntityValidationConstants
{
    public static class ApplicationUser
    {
        public const int FirstNameMinLength = 2;
        public const int FirstNameMaxLength = 50;
        public const int LastNameMinLength = 2;
        public const int LastNameMaxLength = 50;
    }
    
    public static class MediaItem
    {
        public const int TitleMinLength = 1, TitleMaxLength = 200;
        public const int CreatorMinLength = 2, CreatorMaxLength = 150;
        public const int GenreMinLength = 2, GenreMaxLength = 50;
        public const int ReleaseYearMin = 1450, ReleaseYearMax = 2100;
        public const int DescriptionMinLength = 10, DescriptionMaxLength = 2000;
        public const int CoverImageUrlMaxLength = 2048;
        public const string DiscriminatorColumnName = "MediaType";
        public const int DiscriminatorMaxLength = 20;
        public const string PrintDiscriminatorValue  = "Print", MusicDiscriminatorValue  = "Music", VideoDiscriminatorValue  = "Video";
    }

    public static class PrintMedia
    {
        public const int IsbnMaxLength = 20;
        public const int PublisherMinLength = 2, PublisherMaxLength = 120;
        public const int PageCountMin = 1, PageCountMax = 10000;
        public const int EditionMaxLength = 50;
    }

    public static class MusicMedia
    {
        public const int RecordLabelMinLength = 2, RecordLabelMaxLength = 120;
        public const int TrackCountMin = 1, TrackCountMax = 500;
        public const int DurationMinutesMin = 1, DurationMinutesMax = 2000;
        public const int CatalogNumberMaxLength = 50;
    }
    
    public static class VideoMedia
    {
        public const int StudioMinLength = 2, StudioMaxLength = 120;
        public const int RuntimeMinutesMin = 1, RuntimeMinutesMax = 5000;
        public const int SeasonNumberMin = 1, SeasonNumberMax = 100;
        public const int RegionCodeMaxLength = 20;
    }

    public static class PhysicalCopy
    {
        public const int InventoryNumberMinLength = 3,  InventoryNumberMaxLength = 30;
        public const int ShelfLocationMaxLength = 50;
        public const int NotesMaxLength = 500;
    }

    public static class Loan
    {
        public const int NotesMaxLength = 500;
        public const int DefaultLoanDurationDays = 14;
        public const int MaxActiveLoansPerUser = 5;
    }

    public static class WaitlistEntry
    {
        public const int HoldWindowHours = 48;
    }
}