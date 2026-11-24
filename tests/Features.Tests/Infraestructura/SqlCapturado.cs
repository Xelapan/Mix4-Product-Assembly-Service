using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="DbCommandInterceptor"/> de pruebas: guarda el texto de cada comando que EF envía a SQL Server. Sirve para
/// comprobar que los filtros de una consulta viajan en el <c>WHERE</c> y no se evalúan en el cliente.
/// </summary>
internal sealed class SqlCapturado : DbCommandInterceptor
{
    private readonly ConcurrentQueue<string> _comandos = new();

    public IReadOnlyList<string> Comandos => [.. _comandos];

    public void Limpiar() => _comandos.Clear();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        _comandos.Enqueue(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        _comandos.Enqueue(command.CommandText);
        return ValueTask.FromResult(result);
    }
}
