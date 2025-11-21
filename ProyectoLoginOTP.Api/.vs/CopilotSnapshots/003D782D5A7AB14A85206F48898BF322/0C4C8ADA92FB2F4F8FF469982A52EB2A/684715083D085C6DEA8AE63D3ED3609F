using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class OtpWindow : Window
    {
        private string _emailUsuario;
        private string _userRole;
        private string _username;
        private string _originalPassword;

        public OtpWindow(string email, string rol = "", string username = "", string originalPassword = null)
        {
            InitializeComponent();
            _emailUsuario = email;
            _userRole = rol;
            _username = username;
            _originalPassword = originalPassword ?? string.Empty;
            txtOtp.Focus();
        }

        private async void BtnVerificarOtp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string otp = txtOtp.Text.Trim();

                // Accept 4 or 6 digit numeric OTPs
                if (string.IsNullOrEmpty(otp) || !Regex.IsMatch(otp, "^(\\d{4}|\\d{6})$"))
                {
                    MessageBox.Show("Por favor ingresa un código OTP válido de 4 o 6 dígitos",
                                    "Error",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Warning);
                    return;
                }

                var otpData = new VerifyOtpRequest
                {
                    Email = _emailUsuario,
                    Otp = otp
                };

                using var client = new HttpClient();
                var json = JsonConvert.SerializeObject(otpData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Use API HTTPS port 7158 for verification
                var response = await client.PostAsync("https://localhost:7158/api/Usuarios/verificar-otp", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    // Leer role soportando "role" o "rol"
                    string usernameFromApi = result?.usuario?.username?.ToString() ?? _username;
                    string roleFromApi = result?.usuario?.role?.ToString() ?? result?.usuario?.rol?.ToString() ?? _userRole;
                    bool requiereCambio = false;
                    try
                    {
                        requiereCambio = result?.requiereCambioPassword == true || result?.requiereCambioPassword?.ToString()?.ToLower() == "true";
                    }
                    catch { }

                    Debug.WriteLine($"[OTP] Usuario verificado: {usernameFromApi} - role: {roleFromApi} - requiereCambio: {requiereCambio}");

                    if (requiereCambio)
                    {
                        // After OTP verification, require password change: open CambioPasswordWindow
                        var cambio = new CambioPasswordWindow(usernameFromApi, _originalPassword);
                        var ok = cambio.ShowDialog();
                        if (ok == true)
                        {
                            // Password changed successfully, continue to redirection
                            MessageBox.Show($"✅ Contraseña cambiada. Bienvenido: {usernameFromApi}", "Bienvenido", MessageBoxButton.OK, MessageBoxImage.Information);
                            RedirigirSegunRol(usernameFromApi, roleFromApi);
                        }
                        else
                        {
                            MessageBox.Show("Debes cambiar tu contraseña para continuar.", "Cambio Requerido", MessageBoxButton.OK, MessageBoxImage.Warning);
                            // stay on OTP window so user can re-enter or cancel
                            return;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"🎉 ¡Verificación exitosa!\n\nBienvenido: {usernameFromApi}",
                                       "Bienvenido",
                                       MessageBoxButton.OK,
                                       MessageBoxImage.Information);

                        RedirigirSegunRol(usernameFromApi, roleFromApi);
                    }
                }
                else
                {
                    MessageBox.Show("❌ Código OTP incorrecto o expirado",
                                   "Error",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Error);

                    txtOtp.Clear();
                    txtOtp.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error de conexión: {ex.Message}",
                               "Error",
                               MessageBoxButton.OK,
                               MessageBoxImage.Error);
            }
        }

        private void RedirigirSegunRol(string username, string rol)
        {
            var r = (rol ?? string.Empty).ToLowerInvariant()
                      .Replace("_", "")
                      .Replace("-", "")
                      .Replace(" ", "");

            switch (r)
            {
                case "admin":
                    new AdminWindow(username, rol ?? string.Empty).Show();
                    break;

                case "controlasistencia":
                case "controlasis":
                case "asistencia":
                case "control":
                    // Open FrontendWeb for control role (prefer dev server on 5173, fallback to API-hosted dist on 7158)
                    TryOpenFrontendForControl();
                    break;

                case "docente":
                case "profesor":
                case "teacher":
                    new DocenteWindow(username, rol ?? string.Empty).Show();
                    break;

                default:
                    new BienvenidaWindow(username, rol ?? string.Empty).Show();
                    break;
            }

            this.Close();
        }

        private void TryOpenFrontendForControl()
        {
            var devFrontendBase = "http://localhost:5173";
            var devFrontendUrl = "http://localhost:5173/bien";

            var apiFrontendBase = "https://localhost:7158";
            var apiFrontendUrl = "https://localhost:7158/bien";

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                try
                {
                    var devResp = http.GetAsync(devFrontendBase).Result;
                    if (devResp.IsSuccessStatusCode)
                    {
                        OpenInChrome(devFrontendUrl);
                        return;
                    }
                }
                catch
                {
                    // ignore and try api-hosted
                }

                try
                {
                    var apiResp = http.GetAsync(apiFrontendBase).Result;
                    if (apiResp.IsSuccessStatusCode)
                    {
                        OpenInChrome(apiFrontendUrl);
                        return;
                    }
                }
                catch
                {
                    // ignore
                }

                MessageBox.Show("No se pudo abrir el frontend automáticamente. Verifica que el servidor frontend (dev en 5173) o la build (dist servida desde la API en 7158) estén disponibles.", "Frontend no disponible", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch
            {
                MessageBox.Show("No se pudo abrir el frontend automáticamente.", "Frontend no disponible", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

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
                // ignore
            }

            // fallback to default browser
            try
            {
                var psiDefault = new ProcessStartInfo { FileName = url, UseShellExecute = true };
                Process.Start(psiDefault);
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
                var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

                var candidates = new[] {
                    System.IO.Path.Combine(programFiles, "Google", "Chrome", "Application", exeName),
                    System.IO.Path.Combine(programFilesX86, "Google", "Chrome", "Application", exeName),
                    System.IO.Path.Combine(programFiles, "Microsoft", "Edge", "Application", exeName),
                    System.IO.Path.Combine(programFilesX86, "Microsoft", "Edge", "Application", exeName)
                };

                foreach (var c in candidates)
                {
                    if (System.IO.File.Exists(c)) return c;
                }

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
                        if (System.IO.File.Exists(first)) return first;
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
    }
}