namespace AuthServer.Identity.Application.Interfaces;

public interface ITransientFaultDetector
{
    bool IsConcurrencyOrSerializationConflict(Exception exception);
}
