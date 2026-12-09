namespace FleetOS.Infrastructure.Persistence;

public sealed class RecordRelationshipConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
