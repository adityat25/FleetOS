namespace FleetOS.AI.Interfaces;

public sealed class ChatProviderUnavailableException : Exception
{
    public ChatProviderUnavailableException() : base("The FleetOS chat provider is unavailable.") { }
}
