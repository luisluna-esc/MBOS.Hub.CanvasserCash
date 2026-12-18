using System.Net;
using CanvasserCash.core.Entities.ResponseApi.Details;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using FluentValidation.Results;

namespace CanvasserCash.Application.Services;

/// <summary>Atajos para armar las respuestas estándar de la API (mismo formato que CheckInvoice).</summary>
internal static class ServiceResponses
{
    public static ResponseGetObject Ok(object data) => new()
    {
        Data = data,
        Messages = [],
        StatusCode = HttpStatusCode.OK
    };

    public static ResponseGetObject GetNotFound(string message) => new()
    {
        Messages = [Error(message)],
        StatusCode = HttpStatusCode.NotFound
    };

    public static ResponseGetObject GetForbidden() => new()
    {
        Messages = [Error("No tienes acceso a esta información.")],
        StatusCode = HttpStatusCode.Forbidden
    };

    public static ResponsePost Created(long id, string message) => new()
    {
        Id = id,
        Messages = [new Message { Type = MessageType.Success, Description = message }],
        StatusCode = HttpStatusCode.Created
    };

    public static ResponsePost Success(long id, string message) => new()
    {
        Id = id,
        Messages = [new Message { Type = MessageType.Success, Description = message }],
        StatusCode = HttpStatusCode.OK
    };

    public static ResponsePost BadRequest(long id, IEnumerable<Message> errors) => new()
    {
        Id = id,
        Messages = errors.ToArray(),
        StatusCode = HttpStatusCode.BadRequest
    };

    public static ResponsePost BadRequest(long id, string message) => BadRequest(id, [Error(message)]);

    public static ResponsePost NotFound(long id, string message) => new()
    {
        Id = id,
        Messages = [Error(message)],
        StatusCode = HttpStatusCode.NotFound
    };

    public static ResponsePost Forbidden(long id) => new()
    {
        Id = id,
        Messages = [Error("No tienes acceso a este equipo.")],
        StatusCode = HttpStatusCode.Forbidden
    };

    public static Message Error(string description) => new() { Type = MessageType.Error, Description = description };

    public static List<Message> ToMessages(this ValidationResult result) =>
        result.Errors.Select(e => Error(e.ErrorMessage)).ToList();

    public static (int PageNumber, int PageSize) Page(int pageNumber, int pageSize, core.Configuration.PaginationOptions options) =>
        (pageNumber > 0 ? pageNumber : options.InitialPageNumber, pageSize > 0 ? pageSize : options.InitialPageSize);
}
