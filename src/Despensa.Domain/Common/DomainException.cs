namespace Despensa.Domain.Common;

public abstract class DomainException : Exception
{
    public string Code { get; }

    protected DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string resource, object key)
        : base("not_found", $"{resource} con identificador '{key}' no fue encontrado.")
    {
    }
}

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string code, string message) : base(code, message)
    {
    }
}

public sealed class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message = "Credenciales inválidas.")
        : base("unauthorized", message)
    {
    }
}
