namespace Steward.Api.Administration;

internal static class AdministrativeCommands
{
    public static async Task ExecuteAsync(
        string[] args,
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (args.Length != 2 || args[0] != "admin")
        {
            throw new InvalidOperationException(
                "Expected an administrative command.");
        }

        switch (args[1])
        {
            case "create-user":
                await CreateUserCommand.ExecuteAsync(
                    services,
                    configuration,
                    cancellationToken);

                break;

            case "create-client":
                await CreateClientCommand.ExecuteAsync(
                    services,
                    configuration,
                    cancellationToken);

                break;

            default:
                throw new InvalidOperationException(
                    "Unknown administrative command.");
        }
    }
}
