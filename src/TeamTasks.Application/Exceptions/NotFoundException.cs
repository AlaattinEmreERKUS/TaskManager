using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Application.Exceptions;

/// <summary>Adreste belirtilen kayıt yok.</summary>
public sealed class NotFoundException(string code, string message) : DomainException(code, message);
