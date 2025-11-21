using System;
using System.Windows;
using ProyectoLoginOTP.Wpf.Services;
using Newtonsoft.Json;
using System.Net.Http;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Text;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class LoginWindow : Window
    {
        // Use API port 7158 (API project) - use HTTPS to match API server
        private readonly ApiClient _api = new ApiClient("https://localhost:7158/api");

        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            var username = txtUsuario.Text?.Trim();
            var password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Ingrese usuario y contraseña", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var resp = await _api.LoginAsync(username, password);
                if (resp == null || !resp.Success)
                {
                    MessageBox.Show(resp?.Mensaje ?? "Error en el login", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // After successful login the API sends OTP and returns requiereCambioPassword flag.
                // Open OTP window and pass the original password so CambioPasswordWindow can prefill if needed.
                var emailToUse = string.IsNullOrWhiteSpace(resp.Email) ? resp.Username : resp.Email;
                // Pass requiereCambioPassword flag to OTP window so it knows whether to force password change after verification
                var otpWindow = new OtpWindow(emailToUse, resp.Rol, resp.Username, password, resp.RequiereCambioPassword);
                otpWindow.Show();

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error de conexión: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void OpenBrowser(string url)
        {
            try
            {
                // Try preferred browsers in order: Chrome, Edge. If none found, open default.
                var chrome = GetBrowserPath("chrome.exe");
                if (!string.IsNullOrEmpty(chrome))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = chrome,
                        Arguments = url,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                    return;
                }

                var edge = GetBrowserPath("msedge.exe");
                if (!string.IsNullOrEmpty(edge))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = edge,
                        Arguments = url,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                    return;
                }

                // Fallback to default system behavior
                var defaultPsi = new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                };
                Process.Start(defaultPsi);
            }
            catch
            {
                // ignore
            }
        }

        private static string? GetBrowserPath(string exeName)
        {
            try
            {
                // Common installation paths
                var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

                var candidates = new[] {
                    Path.Combine(programFiles, "Google", "Chrome", "Application", exeName),
                    Path.Combine(programFilesX86, "Google", "Chrome", "Application", exeName),
                    Path.Combine(programFiles, "Microsoft", "Edge", "Application", exeName),
                    Path.Combine(programFilesX86, "Microsoft", "Edge", "Application", exeName)
                };

                foreach (var c in candidates)
                {
                    if (File.Exists(c)) return c;
                }

                // Try to find in PATH
                try
                {
                    var which = new ProcessStartInfo
                    {
                        FileName = "where",
                        Arguments = exeName,
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using var p = Process.Start(which);
                    var output = p?.StandardOutput.ReadToEnd();
                    p?.WaitForExit(2000);
                    if (!string.IsNullOrWhiteSpace(output))
                    {
                        var first = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
                        if (File.Exists(first)) return first;
                    }
                }
                catch
                {
                    // ignore
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private static bool TryStartFrontendDevServerAndOpen(string frontendUrl)
        {
            try
            {
                // Buscar dinámicamente la carpeta FrontendWeb (o cualquier carpeta con package.json y script dev)
                var frontendDir = FindFrontendDirectory("FrontendWeb") ?? FindFrontendDirectory("frontpeticion") ?? FindAnyFrontendByPackageJson();
                if (frontendDir == null)
                {
                    return false;
                }

                var packageJson = Path.Combine(frontendDir, "package.json");
                if (!File.Exists(packageJson))
                {
                    return false;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c npm run dev",
                    WorkingDirectory = frontendDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                Process? proc = null;
                try
                {
                    proc = Process.Start(startInfo);
                }
                catch
                {
                    return false;
                }

                // Esperar en background a que el servidor responda y abrir la URL cuando esté disponible
                Task.Run(async () =>
                {
                    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                    var maxWaitSeconds = 30;
                    var baseUri = new Uri(new Uri(frontendUrl).GetLeftPart(UriPartial.Authority));
                    for (int i = 0; i < maxWaitSeconds; i++)
                    {
                        try
                        {
                            var resp = await http.GetAsync(baseUri);
                            if (resp.IsSuccessStatusCode)
                            {
                                OpenInChrome(frontendUrl);
                                return;
                            }
                        }
                        catch
                        {
                        }

                        await Task.Delay(1000);
                    }
                });

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string? FindFrontendDirectory(string folderName)
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var dir = new DirectoryInfo(baseDir);

                // Subir hasta 8 niveles buscando una carpeta que contenga folderName
                for (int i = 0; i < 8 && dir != null; i++)
                {
                    var candidate = Path.Combine(dir.FullName, folderName);
                    if (Directory.Exists(candidate))
                    {
                        return Path.GetFullPath(candidate);
                    }

                    var candidateLower = Path.Combine(dir.FullName, folderName.ToLowerInvariant());
                    if (Directory.Exists(candidateLower))
                    {
                        return Path.GetFullPath(candidateLower);
                    }

                    // También buscar carpeta en el mismo nivel que el directorio actual (siblings)
                    foreach (var sibling in dir.Parent?.GetDirectories() ?? Array.Empty<DirectoryInfo>())
                    {
                        var sibPath = Path.Combine(sibling.FullName, folderName);
                        if (Directory.Exists(sibPath)) return Path.GetFullPath(sibPath);
                    }

                    dir = dir.Parent;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private static string? FindAnyFrontendByPackageJson()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var dir = new DirectoryInfo(baseDir);

                // Buscar hacia arriba unos niveles y luego buscar package.json archivos en subdirectorios
                for (int up = 0; up < 6 && dir != null; up++)
                {
                    var root = dir.FullName;
                    try
                    {
                        foreach (var file in Directory.EnumerateFiles(root, "package.json", SearchOption.AllDirectories))
                        {
                            try
                            {
                                var content = File.ReadAllText(file);
                                if ((content.Contains("\"dev\"") && content.Contains("vite")) || content.Contains("vite.config"))
                                {
                                    return Path.GetDirectoryName(file);
                                }
                            }
                            catch
                            {
                                // ignorar
                            }
                        }
                    }
                    catch
                    {
                        // ignorar permisos
                    }

                    dir = dir.Parent;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        // Try to open the URL specifically in Chrome; fall back to OpenBrowser if Chrome is not available.
        private static void OpenInChrome(string url)
        {
            try
            {
                var chrome = GetBrowserPath("chrome.exe");
                if (!string.IsNullOrEmpty(chrome))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = chrome,
                        Arguments = url,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                    return;
                }
            }
            catch
            {
                // ignore and fallback
            }

            OpenBrowser(url);
        }

        private void BtnRecuperar_Click(object sender, RoutedEventArgs e)
        {
            var recWindow = new RecuperacionWindow();
            recWindow.ShowDialog();
        }
    }
}