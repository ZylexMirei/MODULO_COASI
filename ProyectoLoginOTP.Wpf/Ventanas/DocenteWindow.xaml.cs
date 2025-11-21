using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class DocenteWindow : Window
    {
        private string _username;

        private readonly HttpClient _httpClient;
        private const string API_BASE_URL = "http://localhost:5173/api";

        public DocenteWindow(string username, string role)
        {
            InitializeComponent();
            _username = username;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            // Uso seguro: FindName puede devolver null si el campo no fue generado
            if (this.FindName("txtUserInfo") is TextBlock txt)
                txt.Text = $"{username} ({role})";

            InitializePanels();
            CargarHorarioPersonal();
        }

        private void InitializePanels()
        {
            HideAllPanels();
            ShowPanelByName("pnlMiHorario");
        }

        private void Menu_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb)
            {
                HideAllPanels();
                switch (rb.Name)
                {
                    case "rbMiHorario":
                        ShowPanelByName("pnlMiHorario");
                        CargarHorarioPersonal();
                        break;
                    case "rbMisClases":
                        ShowPanelByName("pnlMisClases");
                        break;
                    case "rbReportes":
                        ShowPanelByName("pnlReportes");
                        break;
                    case "rbMaterial":
                        ShowPanelByName("pnlMaterial");
                        break;
                    case "rbFormularios":
                        ShowPanelByName("pnlFormularios");
                        _ = CargarDocentesParaFormularios();
                        break;
                }
            }
        }

        private void HideAllPanels()
        {
            string[] panelNames = { "pnlMiHorario", "pnlMisClases", "pnlReportes", "pnlMaterial", "pnlFormularios" };
            foreach (var name in panelNames)
            {
                if (this.FindName(name) is StackPanel panel)
                {
                    panel.Visibility = Visibility.Collapsed;
                }
                else
                {
                    Debug.WriteLine($"[Warning] Panel no disponible: {name}");
                }
            }
        }

        // Muestra panel por nombre (seguro contra null)
        private void ShowPanelByName(string name)
        {
            if (this.FindName(name) is StackPanel p)
            {
                p.Visibility = Visibility.Visible;
            }
            else
            {
                Debug.WriteLine($"[Warning] Intento de mostrar panel inexistente: {name}");
            }
        }

        private void CargarHorarioPersonal()
        {
            try
            {
                var todos = HorarioData.GetHorariosCompletos() ?? new System.Collections.Generic.List<Horario>();
                var filtrados = todos.Where(h => string.Equals(h.Docente?.Trim(), _username?.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

                if (!filtrados.Any())
                {
                    // fallback: mostrar horarios de ejemplo o buscar por fragmento de nombre
                    filtrados = todos.Where(h => !string.IsNullOrEmpty(h.Docente) && h.Docente.ToLower().Contains((_username ?? string.Empty).ToLower())).ToList();
                }

                // Uso seguro de DataGrid por FindName
                if (this.FindName("dataGridMiHorario") is System.Windows.Controls.DataGrid dg)
                    dg.ItemsSource = filtrados;
                else
                    Debug.WriteLine("[Info] dataGridMiHorario no encontrado en XAML.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cargando horario: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var login = new LoginWindow();
            login.Show();
            this.Close();
        }

        // FORMULARIOS

        private async Task CargarDocentesParaFormularios()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{API_BASE_URL}/Usuarios/all");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var usuarios = JsonConvert.DeserializeObject<List<UsuarioView>>(json) ?? new List<UsuarioView>();

                    var docentes = usuarios.Where(u => u.Rol?.ToLower() == "docente").ToList();

                    // Cargar en ComboBox de Recuperatorio
                    if (cbDocenteFormRecup != null)
                    {
                        cbDocenteFormRecup.ItemsSource = docentes;
                        cbDocenteFormRecup.DisplayMemberPath = "NombreCompleto";
                        cbDocenteFormRecup.SelectedValuePath = "Id";
                    }

                    // Cargar en ComboBox de Permiso
                    if (cbDocenteFormPermiso != null)
                    {
                        cbDocenteFormPermiso.ItemsSource = docentes;
                        cbDocenteFormPermiso.DisplayMemberPath = "NombreCompleto";
                        cbDocenteFormPermiso.SelectedValuePath = "Id";
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando docentes: {ex.Message}");
            }
        }

        // FORMULARIO RECUPERATORIO
        private async void BtnEnviarFormRecup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validaciones
                if (cbDocenteFormRecup?.SelectedValue == null)
                {
                    MessageBox.Show("⚠️ Seleccione un docente", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (cbCarreraFormRecup?.SelectedItem == null)
                {
                    MessageBox.Show("⚠️ Seleccione una carrera", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (dpFechaFormRecup?.SelectedDate == null)
                {
                    MessageBox.Show("⚠️ Seleccione la fecha de recuperación", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var fechaRecuperatorio = dpFechaFormRecup.SelectedDate.Value;
                if (fechaRecuperatorio < DateTime.Today)
                {
                    MessageBox.Show("❌ No se puede programar un recuperatorio para una fecha pasada.",
                                  "Fecha Inválida",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                    return;
                }
                if (fechaRecuperatorio <= DateTime.Today.AddDays(1))
                {
                    var result = MessageBox.Show(
                        "⚠️ Está programando un recuperatorio con menos de 48 horas de anticipación.\n¿Está seguro de continuar?",
                        "Confirmación de Urgencia",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result != MessageBoxResult.Yes)
                        return;
                }
                if (string.IsNullOrWhiteSpace(txtMateriaFormRecup?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese la materia", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtAulaFormRecup?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese el aula", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtMotivoFormRecup?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese el motivo de falta", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var carrera = (cbCarreraFormRecup.SelectedItem as ComboBoxItem)?.Content.ToString();

                // Crear solicitud de recuperatorio (sin permiso previo)
                var request = new
                {
                    PermisoId = (int?)null, // Sin permiso asociado inicialmente
                    DocenteId = (int)cbDocenteFormRecup.SelectedValue,
                    FechaRecuperatorio = dpFechaFormRecup.SelectedDate.Value,
                    HoraInicio = new TimeSpan(8, 0, 0), // Hora por defecto
                    HoraFin = new TimeSpan(10, 0, 0),
                    Aula = txtAulaFormRecup.Text,
                    Observaciones = $"Carrera: {carrera} | Materia: {txtMateriaFormRecup.Text} | Motivo: {txtMotivoFormRecup.Text}"
                };

                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{API_BASE_URL}/Recuperatorios", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show(
                        "✅ Solicitud de recuperatorio enviada exitosamente\n\n" +
                        "Su solicitud será revisada por el Jefe de Carrera.",
                        "Solicitud Enviada",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    LimpiarFormularioRecuperatorio();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"❌ Error al enviar solicitud:\n{error}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLimpiarFormRecup_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormularioRecuperatorio();
        }

        private void LimpiarFormularioRecuperatorio()
        {
            if (cbDocenteFormRecup != null) cbDocenteFormRecup.SelectedIndex = -1;
            if (cbCarreraFormRecup != null) cbCarreraFormRecup.SelectedIndex = -1;
            if (dpFechaFormRecup != null) dpFechaFormRecup.SelectedDate = null;
            if (txtMateriaFormRecup != null) txtMateriaFormRecup.Clear();
            if (txtAulaFormRecup != null) txtAulaFormRecup.Clear();
            if (txtMotivoFormRecup != null) txtMotivoFormRecup.Clear();
        }

        // FORMULARIO PERMISO
        private async void BtnEnviarFormPermiso_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validaciones
                
                if (cbDocenteFormPermiso?.SelectedValue == null)
                {
                    MessageBox.Show("⚠️ Seleccione un docente", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (cbCarreraFormPermiso?.SelectedItem == null)
                {
                    MessageBox.Show("⚠️ Seleccione una carrera", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (cbTipoPermiso?.SelectedItem == null)
                {
                    MessageBox.Show("⚠️ Seleccione el tipo de permiso", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (dpFechaInicioFormPermiso?.SelectedDate == null || dpFechaFinFormPermiso?.SelectedDate == null)
                {
                    MessageBox.Show("⚠️ Complete ambas fechas del permiso", "Campos requeridos",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var fechaInicio = dpFechaInicioFormPermiso.SelectedDate.Value;
                var fechaFin = dpFechaFinFormPermiso.SelectedDate.Value;

                if (fechaInicio < DateTime.Today)
                {
                    MessageBox.Show("❌ La fecha de inicio no puede ser anterior a hoy.",
                                  "Fecha Inválida",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                    return;
                }

                if (fechaFin < fechaInicio)
                {
                    MessageBox.Show("❌ La fecha de fin no puede ser anterior a la fecha de inicio.",
                                  "Fechas Inválidas",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                    return;
                }

                if (dpFechaFinFormPermiso?.SelectedDate == null)
                {
                    MessageBox.Show("⚠️ Seleccione la fecha de fin", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtMateriaFormPermiso?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese la materia", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtAulaFormPermiso?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese el aula", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtMotivoFormPermiso?.Text))
                {
                    MessageBox.Show("⚠️ Ingrese el motivo de solicitud", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validar fechas
                if (dpFechaFinFormPermiso.SelectedDate < dpFechaInicioFormPermiso.SelectedDate)
                {
                    MessageBox.Show("⚠️ La fecha de fin no puede ser anterior a la fecha de inicio",
                                  "Error de fechas", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var carrera = (cbCarreraFormPermiso.SelectedItem as ComboBoxItem)?.Content.ToString();
                var tipoPermiso = (cbTipoPermiso.SelectedItem as ComboBoxItem)?.Content.ToString();

                // Crear solicitud de permiso
                var request = new
                {
                    DocenteId = (int)cbDocenteFormPermiso.SelectedValue,
                    TipoPermiso = tipoPermiso,
                    FechaInicio = dpFechaInicioFormPermiso.SelectedDate.Value,
                    FechaFin = dpFechaFinFormPermiso.SelectedDate.Value,
                    Motivo = $"Carrera: {carrera} | Materia: {txtMateriaFormPermiso.Text} | Aula: {txtAulaFormPermiso.Text} | {txtMotivoFormPermiso.Text}"
                };

                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{API_BASE_URL}/Permisos", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show(
                        "✅ Solicitud de permiso enviada exitosamente\n\n" +
                        "Su solicitud será revisada por el Jefe de Carrera.\n" +
                        "Recibirá una notificación una vez procesada.",
                        "Solicitud Enviada",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    LimpiarFormularioPermiso();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"❌ Error al enviar solicitud:\n{error}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLimpiarFormPermiso_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormularioPermiso();
        }

        private void LimpiarFormularioPermiso()
        {
            if (cbDocenteFormPermiso != null) cbDocenteFormPermiso.SelectedIndex = -1;
            if (cbCarreraFormPermiso != null) cbCarreraFormPermiso.SelectedIndex = -1;
            if (cbTipoPermiso != null) cbTipoPermiso.SelectedIndex = -1;
            if (dpFechaInicioFormPermiso != null) dpFechaInicioFormPermiso.SelectedDate = null;
            if (dpFechaFinFormPermiso != null) dpFechaFinFormPermiso.SelectedDate = null;
            if (txtMateriaFormPermiso != null) txtMateriaFormPermiso.Clear();
            if (txtAulaFormPermiso != null) txtAulaFormPermiso.Clear();
            if (txtMotivoFormPermiso != null) txtMotivoFormPermiso.Clear();
        }

        // FIN FORMULARIOS
        private void DpFechaFormRecup_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidarFechaRecuperatorio();
        }

        private void ValidarFechaRecuperatorio()
        {
            if (dpFechaFormRecup?.SelectedDate != null)
            {
                var fechaSeleccionada = dpFechaFormRecup.SelectedDate.Value;
                var hoy = DateTime.Today;

                if (fechaSeleccionada < hoy)
                {
                    MessageBox.Show("❌ No se puede programar un recuperatorio para una fecha pasada.\nSolo se permiten fechas futuras.",
                                  "Fecha Inválida",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    dpFechaFormRecup.SelectedDate = hoy; // Reset a hoy
                }
                else if (fechaSeleccionada == hoy)
                {
                    MessageBox.Show("⚠️ Está programando un recuperatorio para hoy.\nAsegúrese de que sea factible.",
                                  "Confirmación",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);
                }
            }
        }
        private void DpFechaInicioFormPermiso_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidarFechasPermiso();
        }

        private void DpFechaFinFormPermiso_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidarFechasPermiso();
        }

        private void ValidarFechasPermiso()
        {
            if (dpFechaInicioFormPermiso?.SelectedDate != null && dpFechaFinFormPermiso?.SelectedDate != null)
            {
                var fechaInicio = dpFechaInicioFormPermiso.SelectedDate.Value;
                var fechaFin = dpFechaFinFormPermiso.SelectedDate.Value;
                var hoy = DateTime.Today;

                // Validar que la fecha de inicio no sea pasada
                if (fechaInicio < hoy)
                {
                    MessageBox.Show("❌ La fecha de inicio no puede ser anterior a hoy.\nSolo se permiten permisos a partir de la fecha actual.",
                                  "Fecha Inválida",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    dpFechaInicioFormPermiso.SelectedDate = hoy;
                    return;
                }

                // Validar que la fecha fin no sea menor que la fecha inicio
                if (fechaFin < fechaInicio)
                {
                    MessageBox.Show("❌ La fecha de fin no puede ser anterior a la fecha de inicio.",
                                  "Fechas Inválidas",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    dpFechaFinFormPermiso.SelectedDate = fechaInicio;
                    return;
                }

                // Validar que el permiso no sea por más de 30 días
                var diasPermiso = (fechaFin - fechaInicio).TotalDays;
                if (diasPermiso > 30)
                {
                    MessageBox.Show("⚠️ El permiso no puede exceder los 30 días.\nPara permisos más extensos contacte directamente con dirección.",
                                  "Permiso Extendido",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);
                    dpFechaFinFormPermiso.SelectedDate = fechaInicio.AddDays(30);
                }
            }
        }


    }
}