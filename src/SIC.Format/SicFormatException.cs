namespace SIC.Format;

public sealed class SicFormatException : Exception
{
    public SicFormatException(string message) : base(message)
    {
    }

    public SicFormatException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
