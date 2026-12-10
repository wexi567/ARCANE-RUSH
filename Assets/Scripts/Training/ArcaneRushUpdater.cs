using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArcaneRush
{
    public sealed class ArcaneRushUpdater : MonoBehaviour
    {
        private const string ReleasesApi = "https://api.github.com/repos/wexi567/ARCANE-RUSH/releases?per_page=1";
        private const string AssetName = "ARCANE-RUSH-Windows.zip";

        [Serializable] private sealed class ReleaseList { public ReleaseInfo[] items; }
        [Serializable] private sealed class ReleaseInfo
        {
            public string tag_name;
            public AssetInfo[] assets;
        }
        [Serializable] private sealed class AssetInfo
        {
            public string name;
            public string browser_download_url;
        }

        private string status = "Sprawdzanie aktualizacji...";
        private string latestVersion = "";
        private string downloadUrl = "";
        private bool updateAvailable;
        private bool busy;
        private float downloadProgress;

        private void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            StartCoroutine(CheckForUpdates());
#else
            status = "Aktualizacje: Windows build";
#endif
        }

        private IEnumerator CheckForUpdates()
        {
            status = "Sprawdzanie aktualizacji...";
            using (UnityWebRequest request = UnityWebRequest.Get(ReleasesApi))
            {
                request.timeout = 30;
                request.SetRequestHeader("User-Agent", "ARCANE-RUSH-Updater");
                request.SetRequestHeader("Accept", "application/vnd.github+json");
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    status = "Nie udało się sprawdzić aktualizacji.";
                    yield break;
                }

                ReleaseList releases = ParseReleaseList(request.downloadHandler.text);
                if (releases == null || releases.items == null || releases.items.Length == 0)
                {
                    status = "Nie znaleziono informacji o aktualizacjach.";
                    yield break;
                }

                ReleaseInfo release = releases.items[0];
                if (release == null || string.IsNullOrEmpty(release.tag_name))
                {
                    status = "Nie znaleziono informacji o najnowszej wersji.";
                    yield break;
                }

                AssetInfo asset = null;
                if (release.assets != null)
                {
                    foreach (AssetInfo candidate in release.assets)
                    {
                        if (candidate != null && candidate.name == AssetName)
                        {
                            asset = candidate;
                            break;
                        }
                    }
                }

                int latestBuild = GetBuildNumber(release.tag_name);
                int currentBuild = GetBuildNumber(Application.version);
                if (latestBuild > currentBuild && asset != null && !string.IsNullOrEmpty(asset.browser_download_url))
                {
                    latestVersion = release.tag_name;
                    downloadUrl = asset.browser_download_url;
                    updateAvailable = true;
                    status = "Dostępna aktualizacja: " + latestVersion;
                }
                else
                {
                    status = "Gra jest aktualna (" + Application.version + ").";
                }
            }
        }

        private static ReleaseList ParseReleaseList(string json)
        {
            try
            {
                return JsonUtility.FromJson<ReleaseList>("{\"items\":" + json + "}");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static int GetBuildNumber(string version)
        {
            if (string.IsNullOrEmpty(version)) return -1;
            int separator = version.LastIndexOf('-');
            if (separator < 0 || separator == version.Length - 1) return -1;
            return int.TryParse(version.Substring(separator + 1), out int number) ? number : -1;
        }

        private void OnGUI()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (string.IsNullOrEmpty(status)) return;
            const float panelWidth = 330f;
            const float panelHeight = 112f;
            Rect panel = new Rect(Screen.width - panelWidth - 14f, 14f, panelWidth, panelHeight);
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Label("ARCANE RUSH  •  AKTUALIZACJE");
            GUILayout.Label(status);
            if (busy)
            {
                GUILayout.Label("Pobieranie: " + Mathf.RoundToInt(downloadProgress * 100f) + "%");
            }
            else if (updateAvailable)
            {
                if (GUILayout.Button("Pobierz i zainstaluj " + latestVersion))
                    StartCoroutine(DownloadAndInstall());
            }
            GUILayout.EndArea();
#endif
        }

        private IEnumerator DownloadAndInstall()
        {
            if (busy || string.IsNullOrEmpty(downloadUrl)) yield break;
            busy = true;
            status = "Pobieranie aktualizacji...";
            string updateDirectory = Path.Combine(Application.temporaryCachePath, "ArcaneRushUpdate");
            string zipPath = Path.Combine(updateDirectory, AssetName);
            string stagingDirectory = Path.Combine(updateDirectory, "package");
            Directory.CreateDirectory(updateDirectory);
            if (Directory.Exists(stagingDirectory)) Directory.Delete(stagingDirectory, true);

            using (UnityWebRequest request = UnityWebRequest.Get(downloadUrl))
            {
                request.timeout = 600;
                request.downloadHandler = new DownloadHandlerFile(zipPath);
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    downloadProgress = request.downloadProgress;
                    yield return null;
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    status = "Pobieranie nie powiodło się: " + request.error;
                    busy = false;
                    yield break;
                }
            }

            status = "Przygotowywanie instalacji...";
            string appDirectory = Directory.GetParent(Application.dataPath).FullName;
            string executablePath = Process.GetCurrentProcess().MainModule.FileName;
            string scriptPath = Path.Combine(updateDirectory, "InstallUpdate.ps1");
            int processId = Process.GetCurrentProcess().Id;

            string script = "$ErrorActionPreference = 'Stop'\r\n" +
                "try {\r\n" +
                "  $running = Get-Process -Id " + processId + " -ErrorAction SilentlyContinue\r\n" +
                "  if ($running) { $running.WaitForExit() }\r\n" +
                "  Expand-Archive -LiteralPath '" + EscapePowerShell(zipPath) + "' -DestinationPath '" + EscapePowerShell(stagingDirectory) + "' -Force\r\n" +
                "  Copy-Item -Path (Join-Path '" + EscapePowerShell(stagingDirectory) + "' '*') -Destination '" + EscapePowerShell(appDirectory) + "' -Recurse -Force\r\n" +
                "  Start-Process -FilePath '" + EscapePowerShell(executablePath) + "'\r\n" +
                "} catch {\r\n" +
                "  Add-Type -AssemblyName PresentationFramework\r\n" +
                "  [System.Windows.MessageBox]::Show(('Aktualizacja nie powiodła się: ' + $_.Exception.Message), 'ARCANE RUSH') | Out-Null\r\n" +
                "}\r\n";

            try
            {
                File.WriteAllText(scriptPath, script, new UTF8Encoding(false));
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + scriptPath + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(startInfo);
            }
            catch (Exception exception)
            {
                status = "Nie udało się uruchomić instalatora: " + exception.Message;
                busy = false;
                yield break;
            }

            status = "Instalowanie aktualizacji. Gra uruchomi się ponownie.";
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        private static string EscapePowerShell(string value)
        {
            return value.Replace("'", "''");
        }
    }
}
