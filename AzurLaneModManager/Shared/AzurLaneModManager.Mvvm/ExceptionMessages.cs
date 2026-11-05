namespace AzurLaneModManager.Mvvm;

/// <summary>
/// Maps an exception's type to text the user can be shown, so a service never has to author its own display text -
/// its exception carries only the facts (as typed properties), and the app that owns the screen decides the words.
/// An exception with no entry of its own gets the entry of its closest base type that has one, and otherwise the fallback
/// message given to the constructor.
/// </summary>
public sealed class ExceptionMessages
{
    private readonly Dictionary<Type, Func<Exception, string>> _messagesByType = [];
    private readonly string _fallbackMessage;

    public ExceptionMessages(string fallbackMessage)
    {
        _fallbackMessage = fallbackMessage;
    }

    /// <summary>
    /// Registers the text for <typeparamref name="TException"/>, built from the exception itself (its typed properties).
    /// </summary>
    public ExceptionMessages Add<TException>(Func<TException, string> message) where TException : Exception
    {
        _messagesByType[typeof(TException)] = exception => message((TException)exception);

        return this;
    }

    /// <summary>
    /// Registers fixed text for <typeparamref name="TException"/>.
    /// </summary>
    public ExceptionMessages Add<TException>(string message) where TException : Exception =>
        Add<TException>(_ => message);

    public string Describe(Exception exception)
    {
        for (Type? type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (_messagesByType.TryGetValue(type, out Func<Exception, string>? message))
                return message(exception);
        }

        return _fallbackMessage;
    }
}
