using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Api.CurrentUser;

public sealed class UnknownUserException(string message) : DomainException("unknown_user", message);
