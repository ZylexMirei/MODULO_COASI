using Newtonsoft.Json;
using ProyectoLoginOTP.Wpf.Models;
using ProyectoLoginOTP.Wpf.Ventanas;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using static ProyectoLoginOTP.Wpf.Ventanas.AdminWindow;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class DirectorWindow : Window
    {
        private List<Horario> _horariosSistemas = new();
        private List<DocenteReporte> _docentesReporte = new();
        private List<PermisoView> _todosPermisos = new();
        private List<RecuperatorioView> _todosRecuperatorios = new();
        private readonly HttpClient _httpClient;
        private const string API_BASE_URL = "http://localhost:5173/api";

        public DirectorWindow(string username, string role)
        {
            InitializeComponent();
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            InitializeUserInfo(username, role);
            InitializePanels();
            CargarDatosDashboard();
        }

        private void InitializeUserInfo(string username, string role)
        {
            if (txtUserInfo != null)
                txtUserInfo.Text = $"{username} ({role})";
        }

        private void InitializePanels()
        {
            HideAllPanels();
            ShowPanel(pnlDashboard);
        }

        private void Menu_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton radioButton)
            {
                HideAllPanels();

                switch (radioButton.Name)
                {
                    case "rbDashboard":
                        ShowPanel(pnlDashboard);
                        CargarDatosDashboard();
                        break;
                    case "rbDocentes":
                        ShowPanel(pnlDocentes);
                        CargarListaDocentes();
                        break;
                    case "rbHorarios":
                        ShowPanel(pnlHorarios);
                        CargarHorariosSistemas();
                        break;
                    case "rbReportes":
                        ShowPanel(pnlReportes);
                        CargarReportesAlertas();
                        break;
                    case "rbAsistencias":
                        ShowPanel(pnlAsistencias);
                        CargarControlAsistencias();
                        break;
                    case "rbPermisos":
                        ShowPanel(pnlPermisos);
                        _ = CargarPermisosAsync();
                        break;
                    case "rbRecuperatorios":
                        ShowPanel(pnlRecuperatorios);
                        _ = CargarRecuperatoriosAsync();
                        break;
                    case "rbFormularios":
                        ShowPanel(pnlFormularios);
                        _ = CargarDocentesParaFormularios();
                        break;
                }
            }
        }

        private void HideAllPanels()
        {
            var panels = new[] { pnlDashboard, pnlDocentes, pnlHorarios, pnlReportes, pnlAsistencias, pnlPermisos, pnlRecuperatorios, pnlFormularios };
            foreach (var panel in panels)
            {
                if (panel != null)
                    panel.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowPanel(StackPanel panel)
        {
            if (panel != null)
                panel.Visibility = Visibility.Visible;
        }

        private void CargarDatosDashboard()
        {
            try
            {
                _horariosSistemas = FiltrarHorariosSistemas();
                _docentesReporte = GenerarReporteDocentes();
                ActualizarMetricasDashboard();
                CargarAlertasInmediatas();
                CargarResumenSemestres();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar dashboard: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<Horario> FiltrarHorariosSistemas()
        {
            var todosHorarios = HorarioData.GetHorariosCompletos() ?? new List<Horario>();

            var sistemasKeywords = new[]
            {
                "Programación", "Base de Datos", "Estructura de Datos", "Sistemas Operativos",
                "Redes", "Inteligencia Artificial", "Ingeniería de Software", "Algoritmos",
                "Sistemas", "Inteligencia", "Software"
            };

            return todosHorarios
                .Where(h => !string.IsNullOrEmpty(h.Asignatura) &&
                            sistemasKeywords.Any(keyword =>
                                h.Asignatura.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        private List<DocenteReporte> GenerarReporteDocentes()
        {
            var horarios = _horariosSistemas ?? new List<Horario>();

            var docentesUnicos = horarios
                .Where(h => !string.IsNullOrEmpty(h.Docente))
                .Select(h => h.Docente)
                .Distinct()
                .ToList();

            if (!docentesUnicos.Any())
                return new List<DocenteReporte>();

            var random = new Random();
            var reportes = new List<DocenteReporte>();

            foreach (var docente in docentesUnicos)
            {
                var totalClases = random.Next(15, 30);
                var faltas = random.Next(0, 5);
                var retardos = random.Next(0, 8);
                var porcentajeAsistencia = totalClases > 0
                    ? 100 - ((faltas * 100) / totalClases)
                    : 100;

                var estado = porcentajeAsistencia >= 90 ? "Normal" :
                            porcentajeAsistencia >= 80 ? "Alerta" : "Crítico";

                reportes.Add(new DocenteReporte
                {
                    Nombre = docente,
                    TotalClases = totalClases,
                    Faltas = faltas,
                    Retardos = retardos,
                    PorcentajeAsistencia = porcentajeAsistencia,
                    Estado = estado,
                    Semestres = horarios
                        .Where(h => h.Docente == docente && !string.IsNullOrEmpty(h.Semestre))
                        .Select(h => h.Semestre)
                        .Distinct()
                        .ToList()
                });
            }

            return reportes;
        }

        private void ActualizarMetricasDashboard()
        {
            var docentes = _docentesReporte ?? new List<DocenteReporte>();

            if (txtTotalDocentes != null)
                txtTotalDocentes.Text = docentes.Count.ToString();

            var promedioAsistencia = docentes.Any() ? docentes.Average(d => d.PorcentajeAsistencia) : 0;
            if (txtAsistenciaGeneral != null)
                txtAsistenciaGeneral.Text = $"{promedioAsistencia:0}%";

            var docentesAlerta = docentes.Count(d => d.Estado == "Alerta" || d.Estado == "Crítico");
            if (txtDocentesAlerta != null)
                txtDocentesAlerta.Text = docentesAlerta.ToString();

            var semestresCriticos = CalcularSemestresCriticos();
            if (txtSemestresCriticos != null)
                txtSemestresCriticos.Text = semestresCriticos.ToString();
        }

        private int CalcularSemestresCriticos()
        {
            var semestres = (_horariosSistemas ?? new List<Horario>())
                .Select(h => h.Semestre)
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .ToList();

            if (!semestres.Any())
                return 0;

            var random = new Random();
            var max = Math.Min(3, semestres.Count);
            return random.Next(1, max + 1);
        }

        private void CargarAlertasInmediatas()
        {
            pnlAlertasDocentes?.Children.Clear();

            var docentes = _docentesReporte ?? new List<DocenteReporte>();

            var docentesCriticos = docentes
                .Where(d => d.Estado == "Crítico")
                .Take(5)
                .ToList();

            if (!docentesCriticos.Any())
            {
                if (pnlAlertasDocentes != null)
                {
                    pnlAlertasDocentes.Children.Add(new TextBlock
                    {
                        Text = "✅ No hay alertas críticas en este momento",
                        FontSize = 13,
                        Foreground = System.Windows.Media.Brushes.Green,
                        Margin = new Thickness(0, 5, 0, 0)
                    });
                }
                return;
            }

            if (pnlAlertasDocentes != null)
            {
                foreach (var docente in docentesCriticos)
                {
                    var alertaPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };

                    alertaPanel.Children.Add(new TextBlock
                    {
                        Text = "🔴",
                        FontSize = 14,
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });

                    alertaPanel.Children.Add(new TextBlock
                    {
                        Text = $"{docente.Nombre} - {docente.PorcentajeAsistencia}% asistencia ({docente.Faltas} faltas)",
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = System.Windows.Media.Brushes.Red,
                        VerticalAlignment = VerticalAlignment.Center
                    });

                    pnlAlertasDocentes.Children.Add(alertaPanel);
                }
            }
        }

        private void CargarResumenSemestres()
        {
            pnlResumenSemestres?.Children.Clear();

            var semestres = (_horariosSistemas ?? new List<Horario>())
                .Select(h => h.Semestre)
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .OrderBy(s => s)
                .ToList();

            if (!semestres.Any())
            {
                if (pnlResumenSemestres != null)
                {
                    pnlResumenSemestres.Children.Add(new TextBlock
                    {
                        Text = "No se encontraron datos de semestres",
                        FontSize = 13,
                        Foreground = System.Windows.Media.Brushes.Gray
                    });
                }
                return;
            }

            var random = new Random();
            if (pnlResumenSemestres != null)
            {
                foreach (var semestre in semestres)
                {
                    var porcentajeAsistencia = random.Next(75, 96);

                    var semestreCard = new Border
                    {
                        Background = porcentajeAsistencia >= 85 ?
                            System.Windows.Media.Brushes.LightGreen :
                            porcentajeAsistencia >= 75 ?
                            System.Windows.Media.Brushes.LightYellow :
                            System.Windows.Media.Brushes.LightCoral,
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(15, 10, 15, 10),
                        Margin = new Thickness(0, 0, 10, 10)
                    };

                    var stackPanel = new StackPanel();
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = $"Semestre {semestre}",
                        FontWeight = FontWeights.Bold,
                        FontSize = 13
                    });
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = $"{porcentajeAsistencia}% asistencia",
                        FontSize = 12,
                        Foreground = System.Windows.Media.Brushes.DarkSlateGray
                    });

                    semestreCard.Child = stackPanel;
                    pnlResumenSemestres.Children.Add(semestreCard);
                }
            }
        }

        private void CargarListaDocentes()
        {
            pnlListaDocentes?.Children.Clear();

            var docentes = _docentesReporte ?? new List<DocenteReporte>();

            if (!docentes.Any())
            {
                if (pnlListaDocentes != null)
                {
                    pnlListaDocentes.Children.Add(new TextBlock
                    {
                        Text = "No se encontraron docentes de Ingeniería de Sistemas",
                        FontSize = 14,
                        Foreground = System.Windows.Media.Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(20)
                    });
                }
                return;
            }

            if (pnlListaDocentes != null)
            {
                foreach (var docente in docentes.OrderByDescending(d => d.Faltas))
                {
                    var docenteCard = CrearTarjetaDocente(docente);
                    pnlListaDocentes.Children.Add(docenteCard);
                }
            }
        }

        private Border CrearTarjetaDocente(DocenteReporte docente)
        {
            var card = new Border
            {
                Background = docente.Estado == "Normal" ? System.Windows.Media.Brushes.White :
                           docente.Estado == "Alerta" ? System.Windows.Media.Brushes.LightYellow :
                           System.Windows.Media.Brushes.LightCoral,
                BorderBrush = System.Windows.Media.Brushes.LightGray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(15)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var infoStack = new StackPanel();

            var nombreStack = new StackPanel { Orientation = Orientation.Horizontal };
            nombreStack.Children.Add(new TextBlock
            {
                Text = docente.Estado == "Normal" ? "✅" :
                      docente.Estado == "Alerta" ? "⚠️" : "🔴",
                FontSize = 14,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            nombreStack.Children.Add(new TextBlock
            {
                Text = docente.Nombre,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            });
            infoStack.Children.Add(nombreStack);

            infoStack.Children.Add(new TextBlock
            {
                Text = $"Asistencia: {docente.PorcentajeAsistencia}% | Faltas: {docente.Faltas} | Retardos: {docente.Retardos}",
                FontSize = 12,
                Foreground = System.Windows.Media.Brushes.DarkSlateGray,
                Margin = new Thickness(0, 5, 0, 0)
            });

            infoStack.Children.Add(new TextBlock
            {
                Text = $"Semestres: {string.Join(", ", docente.Semestres)}",
                FontSize = 11,
                Foreground = System.Windows.Media.Brushes.Gray,
                Margin = new Thickness(0, 2, 0, 0)
            });

            Grid.SetColumn(infoStack, 0);
            grid.Children.Add(infoStack);

            var button = new Button
            {
                Content = "📊 Ver Detalles",
                Background = System.Windows.Media.Brushes.SteelBlue,
                Foreground = System.Windows.Media.Brushes.White,
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 11,
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = docente.Nombre
            };
            button.Click += BtnVerDetallesDocente_Click;

            Grid.SetColumn(button, 1);
            grid.Children.Add(button);

            card.Child = grid;
            return card;
        }

        private void BtnVerDetallesDocente_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string nombreDocente)
            {
                var docente = (_docentesReporte ?? new List<DocenteReporte>()).FirstOrDefault(d => d.Nombre == nombreDocente);
                if (docente != null)
                {
                    MessageBox.Show(
                        $"📊 Reporte Detallado - {docente.Nombre}\n\n" +
                        $"✅ Asistencia: {docente.PorcentajeAsistencia}%\n" +
                        $"❌ Faltas: {docente.Faltas} de {docente.TotalClases} clases\n" +
                        $"⏰ Retardos: {docente.Retardos}\n" +
                        $"📚 Semestres: {string.Join(", ", docente.Semestres)}\n" +
                        $"🚨 Estado: {docente.Estado}",
                        "Detalles del Docente",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );
                }
            }
        }

        private void CargarHorariosSistemas() { }
        private void CargarReportesAlertas() { }
        private void CargarControlAsistencias() { }

        private void BtnActualizarDocentes_Click(object sender, RoutedEventArgs e)
        {
            CargarListaDocentes();
            MessageBox.Show("Lista de docentes actualizada", "Actualizado",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "¿Estás seguro de que deseas cerrar sesión?",
                "Cerrar Sesión",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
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

                // Validar que sea al menos 1 día después (48 horas)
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

        // PERMISOS
        private async Task CargarPermisosAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{API_BASE_URL}/Permisos");

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error al cargar permisos", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                var permisos = JsonConvert.DeserializeObject<List<PermisoDto>>(json) ?? new List<PermisoDto>();

                _todosPermisos = permisos.Select(p => new PermisoView
                {
                    Id = p.Id,
                    DocenteNombre = p.Docente?.NombreCompleto ?? "N/A",
                    TipoPermiso = p.TipoPermiso,
                    FechaInicio = p.FechaInicio,
                    FechaFin = p.FechaFin,
                    Motivo = p.Motivo,
                    Estado = p.Estado,
                    Observaciones = p.Observaciones
                }).ToList();

                if (dataGridPermisos != null)
                    dataGridPermisos.ItemsSource = _todosPermisos;

                ActualizarEstadisticasPermisos();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cargando permisos: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadisticasPermisos()
        {
            if (txtPermisosPendientes != null)
                txtPermisosPendientes.Text = _todosPermisos.Count(p => p.Estado == "Pendiente").ToString();

            if (txtPermisosAprobados != null)
                txtPermisosAprobados.Text = _todosPermisos.Count(p => p.Estado == "Aprobado").ToString();

            if (txtPermisosRechazados != null)
                txtPermisosRechazados.Text = _todosPermisos.Count(p => p.Estado == "Rechazado").ToString();
        }

        private void FiltrarPermisos(object sender, SelectionChangedEventArgs e)
        {
            if (cbFiltroPermisos?.SelectedItem is ComboBoxItem item && dataGridPermisos != null)
            {
                var filtro = item.Content.ToString();

                if (filtro == "Todos")
                    dataGridPermisos.ItemsSource = _todosPermisos;
                else
                    dataGridPermisos.ItemsSource = _todosPermisos.Where(p => p.Estado == filtro).ToList();
            }
        }

        private async void BtnAprobarPermiso_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int permisoId)
            {
                var result = MessageBox.Show(
                    "¿Está seguro de aprobar este permiso?",
                    "Confirmar Aprobación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    await AprobarPermisoAsync(permisoId);
                }
            }
        }

        private async Task AprobarPermisoAsync(int permisoId)
        {
            try
            {
                var request = new { DirectorId = 1, Observaciones = "Aprobado por dirección" };
                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"{API_BASE_URL}/Permisos/aprobar/{permisoId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Permiso aprobado correctamente", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    await CargarPermisosAsync();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al aprobar permiso: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnRechazarPermiso_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int permisoId)
            {
                var result = MessageBox.Show(
                    "¿Está seguro de rechazar este permiso?",
                    "Confirmar Rechazo",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    await RechazarPermisoAsync(permisoId);
                }
            }
        }

        private async Task RechazarPermisoAsync(int permisoId)
        {
            try
            {
                var request = new { DirectorId = 1, Observaciones = "Rechazado por dirección" };
                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"{API_BASE_URL}/Permisos/rechazar/{permisoId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("❌ Permiso rechazado", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    await CargarPermisosAsync();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al rechazar permiso: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnActualizarPermisos_Click(object sender, RoutedEventArgs e)
        {
            await CargarPermisosAsync();
            MessageBox.Show("Permisos actualizados", "Actualizado",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }
        // FIN PERMISOS


        // RECUPERATORIOS
        private async Task CargarRecuperatoriosAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{API_BASE_URL}/Recuperatorios");

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error al cargar recuperatorios", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                var recuperatorios = JsonConvert.DeserializeObject<List<RecuperatorioDto>>(json) ?? new List<RecuperatorioDto>();

                _todosRecuperatorios = recuperatorios.Select(r => new RecuperatorioView
                {
                    Id = r.Id,
                    DocenteNombre = r.Docente?.NombreCompleto ?? "N/A",
                    FechaRecuperatorio = r.FechaRecuperatorio,
                    HoraInicio = r.HoraInicio.ToString(@"hh\:mm"),
                    HoraFin = r.HoraFin.ToString(@"hh\:mm"),
                    Aula = r.Aula,
                    Estado = r.Estado,
                    Observaciones = r.Observaciones
                }).ToList();

                if (dataGridRecuperatorios != null)
                    dataGridRecuperatorios.ItemsSource = _todosRecuperatorios;

                ActualizarEstadisticasRecuperatorios();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cargando recuperatorios: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadisticasRecuperatorios()
        {
            if (txtRecuperatoriosProgramados != null)
                txtRecuperatoriosProgramados.Text = _todosRecuperatorios.Count(r => r.Estado == "Programado").ToString();

            if (txtRecuperatoriosRealizados != null)
                txtRecuperatoriosRealizados.Text = _todosRecuperatorios.Count(r => r.Estado == "Realizado").ToString();

            if (txtRecuperatoriosCancelados != null)
                txtRecuperatoriosCancelados.Text = _todosRecuperatorios.Count(r => r.Estado == "Cancelado").ToString();
        }

        private void FiltrarRecuperatorios(object sender, SelectionChangedEventArgs e)
        {
            if (cbFiltroRecuperatorios?.SelectedItem is ComboBoxItem item && dataGridRecuperatorios != null)
            {
                var filtro = item.Content.ToString();

                if (filtro == "Todos")
                    dataGridRecuperatorios.ItemsSource = _todosRecuperatorios;
                else
                    dataGridRecuperatorios.ItemsSource = _todosRecuperatorios.Where(r => r.Estado == filtro).ToList();
            }
        }

        private async void BtnCompletarRecuperatorio_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int recuperatorioId)
            {
                await CompletarRecuperatorioAsync(recuperatorioId);
            }
        }

        private async Task CompletarRecuperatorioAsync(int recuperatorioId)
        {
            try
            {
                var response = await _httpClient.PutAsync($"{API_BASE_URL}/Recuperatorios/completar/{recuperatorioId}", null);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Recuperatorio marcado como realizado", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    await CargarRecuperatoriosAsync();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnCancelarRecuperatorio_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int recuperatorioId)
            {
                var result = MessageBox.Show(
                    "¿Está seguro de cancelar este recuperatorio?",
                    "Confirmar Cancelación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    await CancelarRecuperatorioAsync(recuperatorioId);
                }
            }
        }

        private async Task CancelarRecuperatorioAsync(int recuperatorioId)
        {
            try
            {
                var json = JsonConvert.SerializeObject("Cancelado por dirección");
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"{API_BASE_URL}/Recuperatorios/cancelar/{recuperatorioId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("❌ Recuperatorio cancelado", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    await CargarRecuperatoriosAsync();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnActualizarRecuperatorios_Click(object sender, RoutedEventArgs e)
        {
            await CargarRecuperatoriosAsync();
            MessageBox.Show("Recuperatorios actualizados", "Actualizado",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private bool ValidarFechaRecuperatorio(DateTime fecha)
        {
            if (fecha < DateTime.Today)
            {
                MessageBox.Show("❌ La fecha de recuperatorio no puede ser anterior al día de hoy.",
                              "Fecha Inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Validar que no sea más de 30 días en el futuro
            if (fecha > DateTime.Today.AddDays(30))
            {
                MessageBox.Show("❌ La fecha de recuperatorio no puede ser mayor a 30 días desde hoy.",
                              "Fecha Inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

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

        // FIN RECUPERATORIOS

    }

    public class DocenteReporte
    {
        public string Nombre { get; set; } = string.Empty;
        public int TotalClases { get; set; }
        public int Faltas { get; set; }
        public int Retardos { get; set; }
        public int PorcentajeAsistencia { get; set; }
        public string Estado { get; set; } = "Normal";
        public List<string> Semestres { get; set; } = new List<string>();
    }
    public class PermisoView
    {
        public int Id { get; set; }
        public string DocenteNombre { get; set; } = string.Empty;
        public string TipoPermiso { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class PermisoDto
    {
        public int Id { get; set; }
        public DocenteBasic? Docente { get; set; }
        public string TipoPermiso { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class RecuperatorioView
    {
        public int Id { get; set; }
        public string DocenteNombre { get; set; } = string.Empty;
        public DateTime FechaRecuperatorio { get; set; }
        public string HoraInicio { get; set; } = string.Empty;
        public string HoraFin { get; set; } = string.Empty;
        public string Aula { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class RecuperatorioDto
    {
        public int Id { get; set; }
        public DocenteBasic? Docente { get; set; }
        public DateTime FechaRecuperatorio { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public TimeSpan HoraFin { get; set; }
        public string Aula { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class DocenteBasic
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
    }
} 