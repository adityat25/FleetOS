namespace FleetOS.Application.Helpers;

public static class MessageHelper
{
    #region Single Operations

    public static string Created(
        string entity)
        => $"{entity} created successfully.";

    public static string Updated(
        string entity)
        => $"{entity} updated successfully.";

    public static string Deleted(
        string entity)
        => $"{entity} deleted successfully.";

    public static string NotFound(
        string entity)
        => $"{entity} not found.";

    public static string AlreadyExists(
        string entity)
        => $"{entity} already exists.";

    public static string CannotDelete(
        string entity)
        => $"{entity} cannot be deleted.";

    public static string Activated(
        string entity)
        => $"{entity} activated successfully.";

    public static string Deactivated(
        string entity)
        => $"{entity} deactivated successfully.";

    #endregion

    #region Bulk Operations

    public static string Bulk(
        int requestedCount,
        int successCount,
        int failedCount,
        string entityName,
        string actionPastTense)
    {
        var plural = Pluralize(entityName);

        return (requestedCount,
                successCount,
                failedCount) switch
        {
            (1, 1, 0)
                => $"{entityName} {actionPastTense} successfully.",

            (1, 0, 1)
                => $"{entityName} could not be {actionPastTense}.",

            ( > 1, > 0, 0)
                => $"{successCount} {plural} {actionPastTense} successfully.",

            ( > 1, > 0, > 0)
                => $"{successCount} of {requestedCount} {plural} {actionPastTense} successfully. {failedCount} failed.",

            ( > 1, 0, > 0)
                => $"No {plural} were {actionPastTense}.",

            _ =>
                $"Bulk operation completed."
        };
    }

    #endregion

    private static string Pluralize(
        string word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return word;

        if (word.EndsWith("y",
                StringComparison.OrdinalIgnoreCase)
            && word.Length > 1
            && !"aeiou".Contains(
                char.ToLowerInvariant(word[^2])))
        {
            return word[..^1] + "ies";
        }

        return word + "s";
    }
}