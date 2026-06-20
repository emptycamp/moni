using ConsoleAppFramework;
using Moni.Application.Exceptions;

namespace Moni.Cli;

internal sealed class ExceptionFilter(ConsoleAppFilter next) : ConsoleAppFilter(next)
{
    public override async Task InvokeAsync(ConsoleAppContext context, CancellationToken cancellationToken)
    {
        try
        {
            await Next.InvokeAsync(context, cancellationToken);
        }
        catch (UsageException ex)
        {
            Fail(ex.Message, ExitCode.Usage);
        }
        catch (Exception ex)
        {
            Fail(ex.Message, ExitCode.Error);
        }
    }

    private static void Fail(string message, int exitCode)
    {
        Console.Error.WriteLine($"moni: {message}");
        Environment.ExitCode = exitCode;
    }
}
