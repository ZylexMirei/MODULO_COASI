using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class CambioPasswordWindow : Window
    {
        private string _username;

        public CambioPasswordWindow(string username, string originalPassword = null)
        {
            InitializeComponent();
            _username = username;
            txtPasswordActual.Focus();

            if (!string.IsNullOrEmpty(originalPassword))
            {
                // Prefill the current password field if provided (helps UX when coming from login)
                txtPasswordActual.Password = originalPassword;
            }
        }

        private async void BtnCambiarPassword_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var passwordActual = txtPasswordActual.Password;
                var passwordNueva = txtPasswordNueva.Password;
                var passwordConfirmar = txtPasswordConfirmar.Password;

                // Validaciones
                if (string.IsNullOrWhiteSpace(passwordActual) ||
                    string.IsNullOrWhiteSpace(passwordNueva) ||
                    string.IsNullOrWhiteSpace(passwordConfirmar))
                {
                    MessageBox.Show("Todos los campos son obligatorios", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (passwordNueva != passwordConfirmar)
                {
                    MessageBox.Show("Las contraseñas nuevas no coinciden", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtPasswordNueva.Clear();
                    txtPasswordConfirmar.Clear();
                    txtPasswordNueva.Focus();
                    return;
                }

                if (!EsPasswordSegura(passwordNueva))
                {
                    MessageBox.Show("La contraseña debe tener al menos 8 caracteres, incluir mayúsculas, minúsculas, números y símbolos",
                                  "Contraseña insegura", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Cambiar contraseña via API
                var resultado = await CambiarPasswordEnAPI(passwordActual, passwordNueva);

                if (resultado)
                {
                    MessageBox.Show("✅ Contraseña cambiada exitosamente", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cambiar contraseña: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task<bool> CambiarPasswordEnAPI(string passwordActual, string passwordNueva)
        {
            try
            {
                using var client = new HttpClient();
                var requestData = new
                {
                    Username = _username,
                    PasswordActual = passwordActual,
                    PasswordNueva = passwordNueva
                };

                var json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Use API HTTPS endpoint
                var response = await client.PutAsync("https://localhost:7158/api/Usuarios/cambiar-password", content);

                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error del servidor: {errorContent}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
            catch (HttpRequestException)
            {
                MessageBox.Show("Error de conexión con el servidor", "Error de conexión",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private bool EsPasswordSegura(string password)
        {
            // Al menos 8 caracteres, una mayúscula, una minúscula, un número y un símbolo
            var regex = new Regex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$");
            return regex.IsMatch(password);
        }
    }
}