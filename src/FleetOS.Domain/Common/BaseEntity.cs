namespace FleetOS.Domain.Common;

public abstract class BaseEntity<T>
{
    public T Id { get; protected set; } = default!;

    public bool IsActive { get; protected set; } = true;

    public bool IsDeleted { get; protected set; }

    public DateTime CreatedAt { get; protected set; }
        = DateTime.UtcNow;

    public string? CreatedBy { get; protected set; }

    public DateTime? UpdatedAt { get; protected set; }

    public string? UpdatedBy { get; protected set; }

    protected BaseEntity()
    {
    }

    public void SetCreated(
        string? createdBy = "System")
    {
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;

        IsActive = true;
        IsDeleted = false;
    }

    public void SetUpdated(
        string? updatedBy = "System")
    {
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }

    public void SoftDelete(
        string? updatedBy = "System")
    {
        IsDeleted = true;
        IsActive = false;

        SetUpdated(updatedBy);
    }

    public void Activate(
        string? updatedBy = "System")
    {
        IsActive = true;

        SetUpdated(updatedBy);
    }

    public void Deactivate(
        string? updatedBy = "System")
    {
        IsActive = false;

        SetUpdated(updatedBy);
    }
}