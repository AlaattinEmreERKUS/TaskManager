using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Application.Exceptions;

/// <summary>İstek gövdesindeki bir değer geçersiz, örneğin olmayan bir kullanıcıya atama.</summary>
public sealed class InvalidRequestException(string code, string message) : DomainException(code, message);
