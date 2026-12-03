namespace SchemaInfoScanner.Exceptions;

public class InvalidAttributeUsageException : Exception
{
    public InvalidAttributeUsageException(string message)
        : base(message)
    {
        Violations = [message];
    }

    public InvalidAttributeUsageException(string message, Exception innerException)
        : base(message, innerException)
    {
        Violations = [message];
    }

    // 한 파라미터가 규칙을 여럿 어기면 위반마다 한 줄로 알릴 수 있게 따로 들고 있는다.
    public InvalidAttributeUsageException(IReadOnlyList<string> violations)
        : base(string.Join(Environment.NewLine, violations))
    {
        Violations = violations;
    }

    public IReadOnlyList<string> Violations { get; }
}
