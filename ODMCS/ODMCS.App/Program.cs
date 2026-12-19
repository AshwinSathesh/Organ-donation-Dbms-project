using ODMCS.App.Services;
using ODMCS.App.UI;

namespace ODMCS.App;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Contains("--verify", StringComparer.OrdinalIgnoreCase))
        {
            var logArg = args.FirstOrDefault(a => a.StartsWith("--verify-log=", StringComparison.OrdinalIgnoreCase));
            var logPath = logArg?.Substring("--verify-log=".Length);
            return SelfVerifyRunner.RunAsync(logPath).GetAwaiter().GetResult();
        }

        Application.ThreadException += (_, argsEx) =>
        {
            MessageBox.Show(
                $"An unexpected error occurred:\n{argsEx.Exception.Message}",
                "ODMCS Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        Application.Run(new MainShellForm());
        return 0;
    }
}
