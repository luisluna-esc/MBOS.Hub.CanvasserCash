using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public static class DbErrors
{
    /// <summary>
    /// El registro todavía es referenciado por otra tabla (PostgreSQL 23503): hay historial que no se
    /// borra en cascada, así que se responde 400 pidiendo desactivarlo en lugar de un 500.
    /// </summary>
    public static bool IsForeignKeyViolation(this DbUpdateException exception) =>
        exception.InnerException is DbException { SqlState: "23503" };
}
