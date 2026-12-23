namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class RangeAttribute : Attribute
{
    public RangeAttribute(double minimum, double maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    public RangeAttribute(int minimum, int maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    public RangeAttribute(string minimum, string maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    [Obsolete("Use [Range(\"min\", \"max\")] instead. The type argument is not read; the bounds are read as the parameter type.")]
    public RangeAttribute(Type type, string minimum, string maximum)
    {
        OperandType = type;
        Minimum = minimum;
        Maximum = maximum;
    }

    public object Minimum { get; }

    public object Maximum { get; }

    public Type? OperandType { get; }
}
