namespace Perfume.Application.Abstractions;

/// <summary>Raised when data changed between reading and saving (e.g. someone bought the last item first).</summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException(string message, Exception inner) : base(message, inner) { }
}
