namespace MediaVault.Data.Models.Contracts;

public interface IDeletableEntity
{
    bool IsDeleted { get; set; }
}
