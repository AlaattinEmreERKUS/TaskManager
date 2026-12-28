namespace TeamTasks.Domain.Exceptions;

/// <summary>Code istemcinin ayırt edebileceği sabit bir ad, Message ise okunacak açıklamadır.</summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>İstek, görevin veya kullanıcının şu anki durumuyla çelişiyor.</summary>
public sealed class RuleViolationException(string code, string message) : DomainException(code, message);

/// <summary>Kullanıcının bu işlemi yapma yetkisi yok.</summary>
public sealed class ActionForbiddenException(string code, string message) : DomainException(code, message);
