using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;

namespace ArcaneRush.Launcher;

internal sealed class UpdateManifest
{
    public string version { get; set; } = "";
    public string download_url { get; set; } = "";
    public string files_manifest_url { get; set; } = "";
}

internal sealed class GameFilesManifest
{
    public string version { get; set; } = "";
    public List<GameFile> files { get; set; } = [];
}

internal sealed class GameFile
{
    public string path { get; set; } = "";
    public string sha256 { get; set; } = "";
    public string download_url { get; set; } = "";
}

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm(args.Contains("--auto-update-game")));
    }
}

internal sealed class LauncherForm : Form
{
    private const string GameManifestUrl = "https://github.com/wexi567/ARCANE-RUSH/releases/latest/download/version.json";
    private const string GameExecutable = "ARCANE RUSH.exe";
    private static readonly HttpClient Http = CreateHttpClient();

    private readonly bool autoUpdateGame;
    private readonly string root = AppContext.BaseDirectory;
    private readonly string gameDirectory;
    private readonly Label status = new();
    private readonly Label detail = new();
    private readonly ProgressBar progress = new();
    private readonly Button action = new();
    private string gameDownloadUrl = "";
    private string pendingGameVersion = "";
    private GameFilesManifest? latestFilesManifest;
    private bool busy;

    public LauncherForm(bool autoUpdateGame)
    {
        this.autoUpdateGame = autoUpdateGame;
        gameDirectory = Path.Combine(root, "game");
        Text = "ARCANE RUSH Launcher";
        ClientSize = new Size(720, 410);
        MinimumSize = new Size(620, 360);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 16, 22);
        ForeColor = Color.FromArgb(220, 230, 242);
        Font = new Font("Segoe UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var heading = new Label
        {
            Text = "ARCANE RUSH",
            Font = new Font("Segoe UI", 30F, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 235, 255),
            AutoSize = true,
            Location = new Point(42, 48)
        };
        var subtitle = new Label
        {
            Text = "MAGIC ARENA  •  LOW-POLY FANTASY",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(74, 143, 220),
            AutoSize = true,
            Location = new Point(47, 105)
        };
        status.Location = new Point(48, 205);
        status.Size = new Size(620, 28);
        status.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        status.Text = "Sprawdzanie aktualizacji...";
        detail.Location = new Point(48, 238);
        detail.Size = new Size(620, 36);
        detail.ForeColor = Color.FromArgb(139, 154, 174);
        detail.Text = "Połączenie z serwerem wersji.";
        progress.Location = new Point(48, 286);
        progress.Size = new Size(620, 8);
        progress.Style = ProgressBarStyle.Continuous;
        progress.Visible = false;
        action.Text = "GRAJ";
        action.Location = new Point(48, 320);
        action.Size = new Size(180, 46);
        action.FlatStyle = FlatStyle.Flat;
        action.FlatAppearance.BorderColor = Color.FromArgb(48, 107, 174);
        action.BackColor = Color.FromArgb(24, 49, 78);
        action.ForeColor = Color.White;
        action.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        action.Enabled = false;
        action.Click += async (_, _) => await OnAction();
        Controls.AddRange([heading, subtitle, status, detail, progress, action]);
        Shown += async (_, _) => await CheckUpdates();
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ARCANE-RUSH-Launcher/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private async Task CheckUpdates()
    {
        // Game releases never replace the launcher. Only game files are checked and updated.
        await CheckGame();
    }

    private async Task CheckGame()
    {
        SetBusy(true, "Sprawdzanie aktualizacji gry...", "Pobieranie manifestu wersji.");
        try
        {
            var manifest = await ReadManifest(GameManifestUrl);
            pendingGameVersion = manifest.version;
            gameDownloadUrl = manifest.download_url;
            latestFilesManifest = null;
            if (!string.IsNullOrWhiteSpace(manifest.files_manifest_url))
            {
                ValidateReleaseUrl(manifest.files_manifest_url);
                var json = await Http.GetStringAsync(manifest.files_manifest_url);
                latestFilesManifest = JsonSerializer.Deserialize<GameFilesManifest>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                ValidateFilesManifest(latestFilesManifest);
            }

            var executable = Path.Combine(gameDirectory, GameExecutable);
            var installed = ReadVersion(Path.Combine(gameDirectory, "version.txt"), "0");
            var installedManifestPath = Path.Combine(gameDirectory, "files-manifest.json");
            var hasBaseline = File.Exists(installedManifestPath) && latestFilesManifest is not null;
            var needsUpdate = !File.Exists(executable) ||
                CompareVersions(pendingGameVersion, installed) > 0 ||
                (latestFilesManifest is not null && !hasBaseline);

            if (needsUpdate)
            {
                status.Text = File.Exists(executable)
                    ? $"Dostępna aktualizacja gry: {pendingGameVersion}"
                    : $"Pierwsza instalacja gry: {pendingGameVersion}";
                detail.Text = hasBaseline
                    ? "Pobierane będą tylko nowe i zmienione pliki."
                    : "Wymagana jest pełna instalacja bazowa.";
                action.Text = File.Exists(executable) ? "AKTUALIZUJ GRĘ" : "POBIERZ GRĘ";
                SetBusy(false);
                if (autoUpdateGame) await DownloadGame();
                return;
            }

            status.Text = "Gra jest aktualna.";
            detail.Text = $"Zainstalowana wersja: {installed}";
            action.Text = "GRAJ";
            SetBusy(false);
        }
        catch (Exception ex)
        {
            status.Text = "Nie udało się sprawdzić aktualizacji.";
            detail.Text = ex.Message;
            action.Text = "SPRÓBUJ PONOWNIE";
            SetBusy(false);
            Log(ex);
        }
        finally
        {
            if (!busy) progress.Visible = false;
        }
    }

    private async Task<UpdateManifest> ReadManifest(string url)
    {
        var json = await Http.GetStringAsync(url);
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.version) ||
            string.IsNullOrWhiteSpace(manifest.download_url) ||
            !Uri.TryCreate(manifest.download_url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.Host != "github.com")
            throw new InvalidDataException("Manifest aktualizacji ma nieprawidłowy format.");
        return manifest;
    }

    private static void ValidateReleaseUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            (uri.Host != "github.com" && uri.Host != "objects.githubusercontent.com"))
            throw new InvalidDataException("Manifest zawiera niedozwolony adres pliku aktualizacji.");
    }

    private static void ValidateFilesManifest(GameFilesManifest? manifest)
    {
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.version) || manifest.files is null)
            throw new InvalidDataException("Manifest plików jest nieprawidłowy.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.files)
        {
            if (string.IsNullOrWhiteSpace(file.path) ||
                string.IsNullOrWhiteSpace(file.sha256) ||
                file.sha256.Length != 64 ||
                !file.sha256.All(Uri.IsHexDigit) ||
                string.IsNullOrWhiteSpace(file.download_url) ||
                !seen.Add(file.path))
                throw new InvalidDataException("Manifest zawiera nieprawidłowy lub powtórzony wpis.");
            ValidateRelativePath(file.path);
            ValidateReleaseUrl(file.download_url);
        }
    }

    private static string ValidateRelativePath(string relativePath)
    {
        var normalized = relativePath.Replace('\\\\', '/');
        if (Path.IsPathRooted(normalized) || normalized.Split('/').Any(part =>
            part.Length == 0 || part == "." || part == ".." || part.Contains(':')))
            throw new InvalidDataException("Manifest zawiera niebezpieczną ścieżkę pliku.");
        return normalized.Replace('/', Path.DirectorySeparatorChar);
    }

    private async Task OnAction()
    {
        if (busy) return;
        if (action.Text == "GRAJ") { LaunchGame(); return; }
        if (action.Text == "SPRÓBUJ PONOWNIE") { await CheckUpdates(); return; }
        await DownloadGame();
    }

    private async Task DownloadGame()
    {
        if (string.IsNullOrWhiteSpace(gameDownloadUrl)) { await CheckGame(); return; }
        var canPatch = latestFilesManifest is not null &&
            File.Exists(Path.Combine(gameDirectory, "files-manifest.json")) &&
            File.Exists(Path.Combine(gameDirectory, GameExecutable));
        SetBusy(true, canPatch ? "Przygotowywanie aktualizacji różnicowej..." : "Pobieranie gry...",
            canPatch ? "Porównywanie sum SHA-256 zainstalowanych plików." : "Pobieranie pełnego archiwum bazowego.");

        var temp = Path.Combine(Path.GetTempPath(), "ArcaneRushUpdate", Guid.NewGuid().ToString("N"));
        var zip = Path.Combine(temp, "game.zip");
        var staged = Path.Combine(root, ".arcane-game-stage-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(temp);
            if (canPatch)
                await StageDifferentialUpdate(staged);
            else
            {
                await DownloadFile(gameDownloadUrl, zip);
                status.Text = "Rozpakowywanie pełnej instalacji...";
                SafeExtract(zip, staged);
                if (!File.Exists(Path.Combine(staged, GameExecutable)))
                    throw new InvalidDataException($"Archiwum nie zawiera {GameExecutable}.");
                if (latestFilesManifest is not null)
                    await SaveManifest(staged, latestFilesManifest);
            }

            File.WriteAllText(Path.Combine(staged, "version.txt"), pendingGameVersion);
            await SwapGameDirectory(staged);
            TryDelete(temp);
            status.Text = "Aktualizacja zakończona.";
            detail.Text = $"Zainstalowano wersję {pendingGameVersion}.";
            action.Text = "GRAJ";
            SetBusy(false);
            if (autoUpdateGame) LaunchGame();
        }
        catch (Exception ex)
        {
            TryDelete(temp);
            TryDelete(staged);
            status.Text = "Aktualizacja nie powiodła się.";
            detail.Text = ex.Message;
            action.Text = "SPRÓBUJ PONOWNIE";
            SetBusy(false);
            Log(ex);
        }
    }

    private async Task StageDifferentialUpdate(string staged)
    {
        var manifest = latestFilesManifest ?? throw new InvalidDataException("Brak manifestu różnicowego.");
        var installedManifestPath = Path.Combine(gameDirectory, "files-manifest.json");
        var installed = JsonSerializer.Deserialize<GameFilesManifest>(
            await File.ReadAllTextAsync(installedManifestPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        ValidateFilesManifest(installed);
        DirectoryCopy(gameDirectory, staged);

        var oldByPath = installed!.files.ToDictionary(x => x.path, StringComparer.OrdinalIgnoreCase);
        var keep = new HashSet<string>(manifest.files.Select(x => ValidateRelativePath(x.path)),
            StringComparer.OrdinalIgnoreCase);
        var changed = new List<GameFile>();
        foreach (var file in manifest.files)
        {
            var relative = ValidateRelativePath(file.path);
            var destination = Path.Combine(staged, relative);
            var sameHash = oldByPath.TryGetValue(file.path, out var old) &&
                string.Equals(old.sha256, file.sha256, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(destination);
            if (sameHash)
            {
                var actual = await ComputeSha256(destination);
                sameHash = string.Equals(actual, file.sha256, StringComparison.OrdinalIgnoreCase);
            }
            if (!sameHash) changed.Add(file);
        }

        status.Text = $"Aktualizowanie {changed.Count} z {manifest.files.Count} plików...";
        var completed = 0;
        foreach (var file in changed)
        {
            var relative = ValidateRelativePath(file.path);
            var destination = Path.Combine(staged, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            await DownloadFile(file.download_url, destination);
            var actual = await ComputeSha256(destination);
            if (!string.Equals(actual, file.sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Suma kontrolna pliku {file.path} nie zgadza się.");
            completed++;
            progress.Value = changed.Count == 0 ? 100 : completed * 100 / changed.Count;
            detail.Text = $"Pobrano zmienione pliki: {completed}/{changed.Count}";
        }

        foreach (var file in Directory.EnumerateFiles(staged, "*", SearchOption.AllDirectories).ToArray())
        {
            var relative = Path.GetRelativePath(staged, file);
            if (relative.Equals("version.txt", StringComparison.OrdinalIgnoreCase) ||
                relative.Equals("files-manifest.json", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!keep.Contains(relative))
                File.Delete(file);
        }
        foreach (var dir in Directory.EnumerateDirectories(staged, "*", SearchOption.AllDirectories)
            .OrderByDescending(x => x.Length))
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);

        await SaveManifest(staged, manifest);
    }

    private async Task SwapGameDirectory(string staged)
    {
        var runningGames = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExecutable));
        if (runningGames.Length > 0)
        {
            var ids = string.Join(", ", runningGames.Select(p => p.Id));
            foreach (var process in runningGames) process.Dispose();
            throw new InvalidOperationException(
                $"Gra ARCANE RUSH nadal działa (PID: {ids}). Zamknij grę całkowicie i ponów próbę.");
        }

        var backup = gameDirectory + ".previous";
        TryDelete(backup);
        if (Directory.Exists(gameDirectory))
            await MoveDirectoryWithRetry(gameDirectory, backup);
        try
        {
            await MoveDirectoryWithRetry(staged, gameDirectory);
            TryDelete(backup);
        }
        catch
        {
            if (!Directory.Exists(gameDirectory) && Directory.Exists(backup))
                await MoveDirectoryWithRetry(backup, gameDirectory);
            throw;
        }
    }

    private static async Task SaveManifest(string directory, GameFilesManifest manifest)
    {
        var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(directory, "files-manifest.json"), json);
    }

    private static async Task<string> ComputeSha256(string path)
    {
        await using var stream = File.OpenRead(path);
        var hash = await System.Security.Cryptography.SHA256.HashDataAsync(stream);
        return Convert.ToHexString(hash);
    }

    private static void DirectoryCopy(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        foreach (var directory in Directory.GetDirectories(source))
            DirectoryCopy(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    private async Task DownloadFile(string url, string destination)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? 0;
        await using var input = await response.Content.ReadAsStreamAsync();
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        var buffer = new byte[128 * 1024];
        long received = 0;
        int read;
        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read));
            received += read;
            if (total > 0)
            {
                progress.Value = (int)Math.Clamp(received * 100 / total, 0, 100);
                detail.Text = $"Pobrano {received / 1024d / 1024d:0.0} / {total / 1024d / 1024d:0.0} MB";
            }
            else detail.Text = $"Pobrano {received / 1024d / 1024d:0.0} MB";
            Application.DoEvents();
        }
    }

    private static async Task MoveDirectoryWithRetry(string source, string destination)
    {
        IOException? lastError = null;
        for (var attempt = 1; attempt <= 8; attempt++)
        {
            try
            {
                Directory.Move(source, destination);
                return;
            }
            catch (IOException ex)
            {
                lastError = ex;
                Log(ex);
                if (attempt < 8) await Task.Delay(TimeSpan.FromMilliseconds(750));
            }
        }

        throw new IOException(
            $"Windows blokuje pliki aktualizacji. Zamknij ARCANE RUSH i inne programy korzystające z folderu gry, a następnie ponów próbę. Szczegóły: {lastError?.Message}",
            lastError);
    }

    private static void SafeExtract(string zipPath, string destination)
    {
        Directory.CreateDirectory(destination);
        var rootPath = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            var target = Path.GetFullPath(Path.Combine(destination, entry.FullName));
            if (!target.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Archiwum zawiera nieprawidłową ścieżkę.");
        }
        archive.ExtractToDirectory(destination, overwriteFiles: true);
    }

    private void LaunchGame()
    {
        var executable = Path.Combine(gameDirectory, GameExecutable);
        if (!File.Exists(executable))
        {
            status.Text = "Nie znaleziono plików gry.";
            detail.Text = "Uruchom pobieranie aktualizacji.";
            action.Text = "POBIERZ GRĘ";
            action.Enabled = true;
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(executable) { WorkingDirectory = gameDirectory, UseShellExecute = true });
            Close();
        }
        catch (Exception ex)
        {
            status.Text = "Nie udało się uruchomić gry.";
            detail.Text = ex.Message;
            Log(ex);
        }
    }

    private void SetBusy(bool value, string? message = null, string? subMessage = null)
    {
        busy = value;
        if (message is not null) status.Text = message;
        if (subMessage is not null) detail.Text = subMessage;
        progress.Visible = value;
        if (value) progress.Value = 0;
        action.Enabled = !value;
    }

    private static int CompareVersions(string left, string right)
    {
        if (long.TryParse(left, out var a) && long.TryParse(right, out var b)) return a.CompareTo(b);
        return Version.TryParse(left, out var va) && Version.TryParse(right, out var vb)
            ? va.CompareTo(vb) : string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadVersion(string path, string fallback)
    {
        try { return File.ReadAllText(path).Trim() is { Length: > 0 } value ? value : fallback; }
        catch { return fallback; }
    }

    private static string Ps(string value) => value.Replace("'", "''");
    private static void TryDelete(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }
    private static void Log(Exception ex)
    {
        try { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "launcher_debug.log"), $"[{DateTime.Now:O}] {ex}\n"); } catch { }
    }
}
