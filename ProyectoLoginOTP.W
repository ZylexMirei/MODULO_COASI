pf\Ventanas\OtpWindow.xaml.cs
using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class OtpWindow : Window
    {
        private string _emailUsuario;
        private string _userRole;
        private string _username;

        public OtpWindow(string email, string rol = "", string username = "")
        {
            InitializeComponent();
            _emailUsuario = email;
            _userRole = rol;
            _username = username;
            txtOtp.Focus();
        }

        private async void BtnVerificarOtp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string otp = txtOtp.Text.Trim();

                if (string.IsNullOrEmpty(otp) || otp.Length != 6)
                {
                    MessageBox.Show("Por favor ingresa un código OTP válido de 6 dígitos",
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

                var response = await client.PostAsync("http://localhost:5173/api/Usuarios/verificar-otp", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    string usernameFromApi = result?.usuario?.username?.ToString() ?? _username;
                    string roleFromApi = result?.usuario?.role?.ToString() ?? _userRole;

                    MessageBox.Show($"🎉 ¡Verificación exitosa!\n\nBienvenido: {usernameFromApi}",
                                   "Bienvenido",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);

                    RedirigirSegunRol(usernameFromApi, roleFromApi);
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

        // Normaliza el rol y abre la ventana correspondiente
        private void RedirigirSegunRol(string username, string rol)
        {
            var r = (rol ?? string.Empty).ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");

            switch (r)
            {
                case "admin":
                    var adminWindow = new AdminWindow(username, rol);
                    adminWindow.Show();
                    break;

                case "controlasistencia":
                case "controlasis":
                case "asistencia":
                case "control":
                    var controlWindow = new ControlAsistenciaWindow(username);
                    controlWindow.Show();
                    break;

                case "docente":
                case "profesor":
                case "teacher":
                    var docenteWindow = new DocenteWindow(username, rol);
                    docenteWindow.Show();
                    break;

                case "director":
                case "jefecarrera":
                case "jefe":
                    // Si en el futuro se crea DirectorWindow, reemplazar este fallback
                    MessageBox.Show("Ventana de Jefe/Director próximamente", "En desarrollo");
                    break;

                default:
                    var bienvenidaWindow = new BienvenidaWindow(username, rol);
                    bienvenidaWindow.Show();
                    break;
            }

            this.Close();
        }
    }
}pf\Ventanas\OtpWindow.xaml.cs
using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class OtpWindow : Window
    {
        private string _emailUsuario;
        private string _userRole;
        private string _username;

        public OtpWindow(string email, string rol = "", string username = "")
        {
            InitializeComponent();
            _emailUsuario = email;
            _userRole = rol;
            _username = username;
            txtOtp.Focus();
        }

        private async void BtnVerificarOtp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string otp = txtOtp.Text.Trim();

                if (string.IsNullOrEmpty(otp) || otp.Length != 6)
                {
                    MessageBox.Show("Por favor ingresa un código OTP válido de 6 dígitos",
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

                var response = await client.PostAsync("http://localhost:5173/api/Usuarios/verificar-otp", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    string usernameFromApi = result?.usuario?.username?.ToString() ?? _username;
                    string roleFromApi = result?.usuario?.role?.ToString() ?? _userRole;

                    MessageBox.Show($"🎉 ¡Verificación exitosa!\n\nBienvenido: {usernameFromApi}",
                                   "Bienvenido",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);

                    RedirigirSegunRol(usernameFromApi, roleFromApi);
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

        // Normaliza el rol y abre la ventana correspondiente
        private void RedirigirSegunRol(string username, string rol)
        {
            var r = (rol ?? string.Empty).ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");

            switch (r)
            {
                case "admin":
                    var adminWindow = new AdminWindow(username, rol);
                    adminWindow.Show();
                    break;

                case "controlasistencia":
                case "controlasis":
                case "asistencia":
                case "control":
                    var controlWindow = new ControlAsistenciaWindow(username);
                    controlWindow.Show();
                    break;

                case "docente":
                case "profesor":
                case "teacher":
                    var docenteWindow = new DocenteWindow(username, rol);
                    docenteWindow.Show();
                    break;

                case "director":
                case "jefecarrera":
                case "jefe":
                    // Si en el futuro se crea DirectorWindow, reemplazar este fallback
                    MessageBox.Show("Ventana de Jefe/Director próximamente", "En desarrollo");
                    break;

                default:
                    var bienvenidaWindow = new BienvenidaWindow(username, rol);
                    bienvenidaWindow.Show();
                    break;
            }

            this.Close();
        }
    }
}pf\Ventanas\OtpWindow.xaml.cs
using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class OtpWindow : Window
    {
        private string _emailUsuario;
        private string _userRole;
        private string _username;

        public OtpWindow(string email, string rol = "", string username = "")
        {
            InitializeComponent();
            _emailUsuario = email;
            _userRole = rol;
            _username = username;
            txtOtp.Focus();
        }

        private async void BtnVerificarOtp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string otp = txtOtp.Text.Trim();

                if (string.IsNullOrEmpty(otp) || otp.Length != 6)
                {
                    MessageBox.Show("Por favor ingresa un código OTP válido de 6 dígitos",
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

                var response = await client.PostAsync("http://localhost:5173/api/Usuarios/verificar-otp", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    string usernameFromApi = result?.usuario?.username?.ToString() ?? _username;
                    string roleFromApi = result?.usuario?.role?.ToString() ?? _userRole;

                    MessageBox.Show($"🎉 ¡Verificación exitosa!\n\nBienvenido: {usernameFromApi}",
                                   "Bienvenido",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);

                    RedirigirSegunRol(usernameFromApi, roleFromApi);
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

        // Normaliza el rol y abre la ventana correspondiente
        private void RedirigirSegunRol(string username, string rol)
        {
            var r = (rol ?? string.Empty).ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");

            switch (r)
            {
                case "admin":
                    var adminWindow = new AdminWindow(username, rol);
                    adminWindow.Show();
                    break;

                case "controlasistencia":
                case "controlasis":
                case "asistencia":
                case "control":
                    var controlWindow = new ControlAsistenciaWindow(username);
                    controlWindow.Show();
                    break;

                case "docente":
                case "profesor":
                case "teacher":
                    var docenteWindow = new DocenteWindow(username, rol);
                    docenteWindow.Show();
                    break;

                case "director":
                case "jefecarrera":
                case "jefe":
                    // Si en el futuro se crea DirectorWindow, reemplazar este fallback
                    MessageBox.Show("Ventana de Jefe/Director próximamente", "En desarrollo");
                    break;

                default:
                    var bienvenidaWindow = new BienvenidaWindow(username, rol);
                    bienvenidaWindow.Show();
                    break;
            }

            this.Close();
        }
    }
}