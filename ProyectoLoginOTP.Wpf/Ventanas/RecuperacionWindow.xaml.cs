using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using Newtonsoft.Json;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    /// <summary>
    /// Lógica de interacción para RecuperacionWindow.xaml
    /// </summary>
    public partial class RecuperacionWindow : Window
    {
        public RecuperacionWindow()
        {
            InitializeComponent();
        }

        private async void BtnEnviarOtpRec_Click(object sender, RoutedEventArgs e)
        {
            var email = txtEmailRec.Text?.Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                MessageBox.Show("Ingrese su email", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var client = new HttpClient();
                var payload = new { Email = email };
                var json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var resp = await client.PostAsync("http://localhost:5173/api/Usuarios/enviar-otp-recuperacion", content);

                if (resp.IsSuccessStatusCode)
                    MessageBox.Show("Se envió el código de recuperación a tu correo", "Enviado", MessageBoxButton.OK, MessageBoxImage.Information);
                else
                {
                    var err = await resp.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error enviando OTP: {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnVerificarYReset_Click(object sender, RoutedEventArgs e)
        {
            var email = txtEmailRec.Text?.Trim();
            var otp = txtOtpRec.Text?.Trim();
            var newPass = txtNewPasswordRec.Password;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp) || string.IsNullOrWhiteSpace(newPass))
            {
                MessageBox.Show("Complete todos los campos", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var client = new HttpClient();
                var payload = new { Email = email, Otp = otp, NewPassword = newPass };
                var json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var resp = await client.PostAsync("http://localhost:5173/api/Usuarios/reset-password", content);

                if (resp.IsSuccessStatusCode)
                {
                    MessageBox.Show("Contraseña actualizada correctamente", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    var err = await resp.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error al actualizar contraseña: {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
