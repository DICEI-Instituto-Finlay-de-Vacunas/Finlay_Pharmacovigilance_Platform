using MySqlConnector;
using Serilog.Events;
using Serilog.Formatting;

namespace Finlay.PharmaVigilance.Api.Common;

/// <summary>
/// The server log never holds names, phones, symptoms or tokens. The text of an exception can carry
/// them ("Duplicate entry 'maria@...'"), so of an exception only its type and where it happened are written.
/// </summary>
public sealed class SafeLogFormatter : ITextFormatter
{
    public void Format(LogEvent logEvent, TextWriter output)
    {
        output.Write($"{logEvent.Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{logEvent.Level.ToString()[..3].ToUpperInvariant()}] ");
        logEvent.RenderMessage(output);
        output.WriteLine();

        for (var exception = logEvent.Exception; exception is not null; exception = exception.InnerException)
        {
            var code = exception is MySqlException sql ? $" (MySQL {sql.Number})" : "";
            output.WriteLine($"  {exception.GetType().FullName}{code}");
            if (exception.StackTrace is { } trace)
                output.WriteLine(trace);
        }
    }
}
