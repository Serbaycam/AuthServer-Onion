using AuthServer.Identity.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AuthServer.Identity.Persistence;

public sealed class PostgresTransientFaultDetector : ITransientFaultDetector
{
    public bool IsConcurrencyOrSerializationConflict(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException)
                return true;

            if (current is PostgresException postgres && postgres.SqlState is "40001" or "40P01")
                return true;

            if (current is AggregateException aggregate &&
                aggregate.InnerExceptions.Any(IsConcurrencyOrSerializationConflict))
                return true;
        }

        return false;
    }
}
