namespace Application;

public abstract class AppException : Exception
{
    protected AppException(string code, string message) : base(message) => Code = code;

    public string Code { get; }
    public abstract int Status { get; }
    public virtual IReadOnlyDictionary<string, string>? Fields => null;
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base("not_found", message) { }
    public override int Status => 404;
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base("forbidden", message) { }
    public override int Status => 403;
}

public sealed class ValidationException : AppException
{
    private readonly IReadOnlyDictionary<string, string>? _fields;

    public ValidationException(string message, IReadOnlyDictionary<string, string>? fields = null)
        : base("validation", message) => _fields = fields;

    public override int Status => 400;
    public override IReadOnlyDictionary<string, string>? Fields => _fields;
}
