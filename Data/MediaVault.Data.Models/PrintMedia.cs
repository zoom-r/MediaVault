using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Printed media item such as a book, comic, graphic novel, manga, or artbook")]
public class PrintMedia: MediaItem
{
    [Comment("Format of the printed media item")]
    public PrintFormat PrintFormat { get; set; }
    
    [Comment("International Standard Book Number for the printed item, if applicable")]
    public string? ISBN { get; set; }

    [Comment("Publisher of the printed media item")]
    public string Publisher { get; set; } = null!;
    
    [Comment("Total number of pages in the printed media item")]
    public int PageCount { get; set; }
    
    [Comment("Edition details for the printed item, if specified")]
    public string? Edition { get; set; }
}