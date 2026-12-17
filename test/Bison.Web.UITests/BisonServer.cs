using System.Diagnostics;
using System.Text;

namespace Bison.Web.UITests;

// [SetUpFixture] means that NUnit runs [OneTimeSetUp] once before all tests in this namespace
// and [OneTimeTearDown] once after them. So Bison only has to start once per test run.
//
// Bison runs as its own process, because the browser needs a real network port.
// WebApplicationFactory (as in Bison.Tests) runs the app without a port, so Chromium can't reach it.
[SetUpFixture]
public class BisonServer
{
    public const string BaseUrl = "http://127.0.0.1:5299";

    // Bison must run in the same configuration as the tests: Debug in the PR workflow and Release in the release workflow.
#if DEBUG
    private const string BuildConfiguration = "Debug";
#else
    private const string BuildConfiguration = "Release";
#endif

    private Process? _process;
    private string? _databaseFolder;

    private readonly StringBuilder _errorOutput = new();

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        // The tests get their own database, so they never touch your local bison.db.
        _databaseFolder = Path.Combine(Path.GetTempPath(), "bison-uitests-" + Guid.NewGuid());
        Directory.CreateDirectory(_databaseFolder);

        // --no-build: the test project has already built Bison (see ProjectReference in .csproj).
        // --no-launch-profile: otherwise launchSettings.json would decide the port instead of us.
        var startInfo = new ProcessStartInfo("dotnet", $"run --no-build --no-launch-profile --configuration {BuildConfiguration}")
        {
            WorkingDirectory = Path.Combine(FindRepositoryRoot(), "src", "Bison.Web"),
            RedirectStandardError = true
        };
        startInfo.Environment["ASPNETCORE_URLS"] = BaseUrl;
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["BISONDBPATH"] = Path.Combine(_databaseFolder, "bison.db");

        _process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start Bison.");

        _process.ErrorDataReceived += (_, e) => { if (e.Data is not null) _errorOutput.AppendLine(e.Data); };
        _process.BeginErrorReadLine();

        await WaitUntilServerRespondsAsync();
    }

    [OneTimeTearDown]
    public void Stop()
    {
        if (_process is { HasExited: false })
        {
            // entireProcessTree, because 'dotnet run' starts Bison itself as a child process.
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit();
        }

        _process?.Dispose();

        if (_databaseFolder is not null)
        {
            Directory.Delete(_databaseFolder, recursive: true);
        }
    }

    // 'dotnet run' returns immediately, so we keep asking until Bison is ready to respond.
    private async Task WaitUntilServerRespondsAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(60);

        while (DateTime.UtcNow < deadline)
        {
            if (_process!.HasExited)
            {
                _process.WaitForExit(); // makes sure the last stderr text has arrived
                throw new InvalidOperationException(
                $"Bison exited during startup (exit code {_process.ExitCode}):{Environment.NewLine}{_errorOutput}");
            }

            try
            {
                var response = await client.GetAsync(BaseUrl);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                // Bison isn't responding yet, so we try again.
            }

            await Task.Delay(250);
        }

        throw new TimeoutException("Bison failed to respond within 60 seconds.");
    }

    // The tests run from bin/Debug/net8.0, so we go up through the folders until we find the root of the repo.
    private static string FindRepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Bison.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("Could not find Bison.sln.");
    }
}
