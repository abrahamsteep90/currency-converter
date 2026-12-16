namespace CurrencyConverter.Core.Rates;

/// <summary>No usable rates could be obtained: the source was unreachable or sent something unreadable.</summary>
public sealed class ExchangeRatesUnavailableException : Exception
{
    public ExchangeRatesUnavailableException()
    {
    }

    public ExchangeRatesUnavailableException(string message)
        : base(message)
    {
    }

    public ExchangeRatesUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
