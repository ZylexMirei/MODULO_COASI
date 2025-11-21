using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using ProyectoLoginOTP.Wpf.Models;
using ProyectoLoginOTP.Wpf.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class AdminWindow : Window
    {
        private string _username = string.Empty;
        private string _role = string.Empty;
        private List<ParaleloUI> _paralelosTemporales = new List<ParaleloUI>();
        private int _materiaEditandoId = 0;

        private readonly HttpClient _httpClient;
        private const string API_BASE_URL = "http://localhost:5173/api";

        private List<PermisoView> _todosPermisos = new();
        private List<RecuperatorioView> _todosRecuperatorios = new();

        //NUEVO
        public class ParaleloUI
        {
            public string Numero { get; set; } = string.Empty;
            public string Aula { get; set; } = string.Empty;
            public string Docente { get; set; } = string.Empty;

            public string DisplayInfo => $"Paralelo {Numero} - Aula {Aula}";
        }

        // Campos necesarios
        private DatabaseHelper dbHelper = new DatabaseHelper();
        private List<Horario>? _todosHorarios;

        public AdminWindow(string username, string role)
        {
            InitializeComponent();
            _username = username ?? string.Empty;
            _role = role ?? string.Empty;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            InitializeUserInfo(_username, _role);
            InitializePanels();
            CargarDatosDashboard();

            if (btnAbrirRegistro != null)
                btnAbrirRegistro.Visibility = (_role?.ToLower() == "admin") ? Visibility.Visible : Visibility.Collapsed;

            if (_role?.ToLower() == "admin")
            {
                _ = CargarUsuariosAsync();
            }
        }

        private void InitializeUserInfo(string username, string? role)
        {
            if (txtUserInfo != null)
                txtUserInfo.Text = $"{username} ({role ?? string.Empty})";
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
                    case "rbBloqueA":
                        ShowPanel(pnlBloqueA);
                        break;
                    case "rbBloqueB":
                        ShowPanel(pnlBloqueB);
                        break;
                    case "rbHorarios":
                        ShowPanel(pnlHorarios);
                        CargarHorarios();
                        break;
                    case "rbAsistencias":
                        ShowPanel(pnlAsistencias);
                        break;
                    case "rbPermisos":
                        ShowPanel(pnlPermisos);
                        _ = CargarPermisosAsync();
                        break;
                    case "rbRecuperatorios":
                        ShowPanel(pnlRecuperatorios);
                        _ = CargarRecuperatoriosAsync();
                        _ = CargarDocentesParaRecuperatorio();
                        break;
                    case "rbFormularios":
                        ShowPanel(pnlFormularios);
                        _ = CargarDocentesParaFormularios();
                        break;
                    case "rbDocentes":
                        ShowPanel(pnlDocentes);
                        break;
                    case "rbMaterias":
                        ShowPanel(pnlMaterias);
                        _ = CargarMateriasAsync();
                        break;
                    case "rbUsuarios":
                        ShowPanel(pnlUsuarios);
                        _ = CargarUsuariosAsync();
                        break;
                }
            }
        }

        private void HideAllPanels()
        {
            var panels = new[] { pnlDashboard, pnlBloqueA, pnlBloqueB, pnlHorarios, pnlAsistencias, pnlPermisos, pnlRecuperatorios, pnlFormularios, pnlDocentes, pnlUsuarios, pnlMaterias, pnlNuevaMateria };
            foreach (var panel in panels)
            {
                if (panel != null)
                    panel.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowPanel(StackPanel? panel)
        {
            if (panel != null)
                panel.Visibility = Visibility.Visible;
        }

        private void CargarDatosDashboard()
        {
            try
            {
                // Placeholder para cargar métricas
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar datos: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnHorarios_Click(object sender, RoutedEventArgs e)
        {
            if (rbHorarios != null)
                rbHorarios.IsChecked = true;
        }

        private void BtnAsistencias_Click(object sender, RoutedEventArgs e)
        {
            if (rbAsistencias != null)
                rbAsistencias.IsChecked = true;
        }

        private void BtnRecuperatorios_Click(object sender, RoutedEventArgs e)
        {
            if (rbRecuperatorios != null)
                rbRecuperatorios.IsChecked = true;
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

        private void CargarHorarios()
        {
            try
            {
                _todosHorarios = HorarioData.GetHorariosCompletos();

                if (dataGridHorarios != null)
                    dataGridHorarios.ItemsSource = _todosHorarios;

                ActualizarEstadisticasHorarios();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar horarios: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadisticasHorarios()
        {
            if (_todosHorarios == null) return;

            try
            {
                if (txtTotalClases?.IsLoaded == true)
                    txtTotalClases.Text = _todosHorarios.Count.ToString();

                if (txtDocentesActivos?.IsLoaded == true)
                {
                    var docentesUnicos = _todosHorarios
                        .Where(h => !string.IsNullOrEmpty(h.Docente))
                        .Select(h => h.Docente)
                        .Distinct()
                        .Count();
                    txtDocentesActivos.Text = docentesUnicos.ToString();
                }

                if (txtAulasOcupadas?.IsLoaded == true)
                {
                    var aulasUnicas = _todosHorarios
                        .Where(h => !string.IsNullOrEmpty(h.Aula))
                        .Select(h => h.Aula.Split('/')[0])
                        .Distinct()
                        .Count();
                    txtAulasOcupadas.Text = aulasUnicas.ToString();
                }

                if (txtSemestresActivos?.IsLoaded == true)
                {
                    var semestresUnicos = _todosHorarios
                        .Where(h => !string.IsNullOrEmpty(h.Semestre))
                        .Select(h => h.Semestre)
                        .Distinct()
                        .Count();
                    txtSemestresActivos.Text = semestresUnicos.ToString();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en estadísticas: {ex.Message}");
            }
        }

        private void FiltrarHorarios(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_todosHorarios == null) return;

                var horariosFiltrados = _todosHorarios.AsEnumerable();

                if (cbDias?.SelectedItem is ComboBoxItem diaItem &&
                    diaItem.Content?.ToString() != "Todos los días")
                {
                    var diaSeleccionado = diaItem.Content?.ToString();
                    if (!string.IsNullOrEmpty(diaSeleccionado))
                    {
                        horariosFiltrados = horariosFiltrados.Where(h => h.Dia == diaSeleccionado);
                    }
                }

                if (cbSemestres?.SelectedItem is ComboBoxItem semestreItem &&
                    semestreItem.Content?.ToString() != "Todos los semestres")
                {
                    var semestreSeleccionado = semestreItem.Content?.ToString();
                    if (!string.IsNullOrEmpty(semestreSeleccionado))
                    {
                        horariosFiltrados = horariosFiltrados.Where(h => h.Semestre == semestreSeleccionado);
                    }
                }

                var textoBusqueda = txtBuscarDocente?.Text;
                if (!string.IsNullOrWhiteSpace(textoBusqueda) &&
                    textoBusqueda != "Nombre del docente...")
                {
                    horariosFiltrados = horariosFiltrados.Where(h =>
                        !string.IsNullOrEmpty(h.Docente) &&
                        h.Docente.ToLower().Contains(textoBusqueda.ToLower()));
                }

                if (dataGridHorarios?.IsLoaded == true)
                    dataGridHorarios.ItemsSource = horariosFiltrados.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al filtrar horarios: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Funcionalidad de exportación a Excel próximamente", "Exportar",
                           MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TxtBuscarDocente_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtBuscarDocente?.Text == "Nombre del docente...")
            {
                txtBuscarDocente.Text = "";
                txtBuscarDocente.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void TxtBuscarDocente_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBuscarDocente!.Text))
            {
                txtBuscarDocente.Text = "Nombre del docente...";
                txtBuscarDocente.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        // MATERIASSS
        private async Task CargarEstadisticasMateriasAsync()
        {
            try
            {
                using var client = new HttpClient();
                var resp = await client.GetAsync("http://localhost:5173/api/Materias/estadisticas");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var stats = JsonConvert.DeserializeObject<dynamic>(json);

                    if (txtTotalMaterias != null)
                        txtTotalMaterias.Text = stats?.totalMaterias?.ToString() ?? "0";

                    if (txtTotalCarreras != null)
                        txtTotalCarreras.Text = stats?.carrerasUnicas?.ToString() ?? "0";

                    if (txtTotalParalelos != null)
                        txtTotalParalelos.Text = stats?.totalParalelos?.ToString() ?? "0";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando estadísticas: {ex.Message}");
            }
        }
        private async Task CargarMateriasAsync()
        {
            try
            {
                using var client = new HttpClient();
                var resp = await client.GetAsync("http://localhost:5173/api/Materias");

                if (!resp.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error al cargar materias: {resp.StatusCode}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var json = await resp.Content.ReadAsStringAsync();


                var materias = JsonConvert.DeserializeObject<List<Materia>>(json) ?? new List<Materia>();


                if (dataGridMaterias != null)
                {
                    dataGridMaterias.ItemsSource = materias;
                }

                await CargarEstadisticasMateriasAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cargando materias: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void FiltrarMaterias(object sender, SelectionChangedEventArgs e)
        {
            if (dataGridMaterias?.ItemsSource is List<Materia> materias && cbCarreraMaterias?.SelectedItem is ComboBoxItem item)
            {
                var carreraSeleccionada = item.Content?.ToString();

                if (carreraSeleccionada == "Todas las carreras")
                {
                    dataGridMaterias.ItemsSource = materias;
                }
                else
                {
                    var materiasFiltradas = materias.Where(m => m.Carrera?.ToString() == carreraSeleccionada).ToList();
                    dataGridMaterias.ItemsSource = materiasFiltradas;
                }
            }
        }

        private async void BtnActualizarMaterias_Click(object sender, RoutedEventArgs e)
        {
            await CargarMateriasAsync();
            MessageBox.Show("Materias actualizadas correctamente", "Actualizado",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }


        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            InitializeFilters();
        }

        private void InitializeFilters()
        {
            try
            {
                if (cbDias != null && cbDias.Items.Count > 0)
                    cbDias.SelectedIndex = cbDias.Items.Count - 1;

                if (cbSemestres != null && cbSemestres.Items.Count > 0)
                    cbSemestres.SelectedIndex = 0;

                if (txtBuscarDocente != null)
                {
                    txtBuscarDocente.Text = "Nombre del docente...";
                    txtBuscarDocente.Foreground = System.Windows.Media.Brushes.Gray;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error inicializando filtros: {ex.Message}");
            }
        }
        private void BtnNuevaMateria_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormularioMateria();
            ShowPanel(pnlNuevaMateria);
        }

        private void LimpiarFormularioMateria()
        {
            _materiaEditandoId = 0;
            _paralelosTemporales.Clear();
            itemsParalelos.ItemsSource = null;

            txtCodigoMateria.Text = "";
            txtNombreMateria.Text = "";
            if (cbCarreraMateria != null && cbCarreraMateria.Items.Count > 0)
                cbCarreraMateria.SelectedIndex = 0;

            txtNumeroParalelo.Text = "1";
            txtAulaParalelo.Text = "LAB1";
            txtDocenteParalelo.Text = "";
        }

        private void BtnAgregarParalelo_Click(object sender, RoutedEventArgs e)
        {
            var numero = txtNumeroParalelo.Text.Trim();
            var aula = txtAulaParalelo.Text.Trim();
            var docente = txtDocenteParalelo.Text.Trim();

            if (string.IsNullOrEmpty(numero) || string.IsNullOrEmpty(aula) || string.IsNullOrEmpty(docente))
            {
                MessageBox.Show("Completa todos los campos del paralelo", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Verificar si ya existe el número de paralelo
            if (_paralelosTemporales.Any(p => p.Numero == numero))
            {
                MessageBox.Show("Ya existe un paralelo con este número", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var nuevoParalelo = new ParaleloUI
            {
                Numero = numero,
                Aula = aula,
                Docente = docente
            };

            _paralelosTemporales.Add(nuevoParalelo);
            ActualizarListaParalelos();

            // Limpiar campos
            txtNumeroParalelo.Text = (int.Parse(numero) + 1).ToString();
            txtAulaParalelo.Text = "LAB" + (int.Parse(numero) + 1).ToString();
            txtDocenteParalelo.Text = "";
            txtNumeroParalelo.Focus();
        }

        // Actualizar lista de paralelos en UI
        private void ActualizarListaParalelos()
        {
            itemsParalelos.ItemsSource = null;
            itemsParalelos.ItemsSource = _paralelosTemporales;
        }

        // Eliminar paralelo
        private void BtnEliminarParalelo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is ParaleloUI paralelo)
            {
                _paralelosTemporales.Remove(paralelo);
                ActualizarListaParalelos();
            }
        }

        // Guardar materia
        private async void BtnGuardarMateria_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var codigo = txtCodigoMateria.Text.Trim();
                var nombre = txtNombreMateria.Text.Trim();
                var carrera = (cbCarreraMateria.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

                // Validaciones
                if (string.IsNullOrEmpty(codigo) || string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(carrera))
                {
                    MessageBox.Show("Completa todos los campos obligatorios", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!_paralelosTemporales.Any())
                {
                    MessageBox.Show("Debe agregar al menos un paralelo", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Preparar datos para la API
                var paralelosDto = _paralelosTemporales.Select(p => new
                {
                    Numero = p.Numero,
                    Aula = p.Aula,
                    Docente = p.Docente
                }).ToList();

                object requestData;

                if (_materiaEditandoId > 0)
                {
                    // Editar materia existente
                    requestData = new
                    {
                        Codigo = codigo,
                        Nombre = nombre,
                        Carrera = carrera,
                        Paralelos = paralelosDto
                    };

                    using var client = new HttpClient();
                    var json = JsonConvert.SerializeObject(requestData);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PutAsync($"http://localhost:5173/api/Materias/{_materiaEditandoId}", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("✅ Materia actualizada correctamente", "Éxito",
                                      MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Error al actualizar materia: {error}", "Error",
                                      MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
                else
                {
                    // Crear nueva materia
                    requestData = new
                    {
                        Codigo = codigo,
                        Nombre = nombre,
                        Carrera = carrera,
                        Paralelos = paralelosDto
                    };

                    using var client = new HttpClient();
                    var json = JsonConvert.SerializeObject(requestData);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync("http://localhost:5173/api/Materias", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("✅ Materia creada correctamente", "Éxito",
                                      MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Error al crear materia: {error}", "Error",
                                      MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                // Regresar al listado y actualizar
                ShowPanel(pnlMaterias);
                await CargarMateriasAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Cancelar edición/creación
        private void BtnCancelarMateria_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("¿Estás seguro que desea salir? Se perderán los cambios no guardados.",
                                       "Salir", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                if (pnlNuevaMateria != null)
                    pnlNuevaMateria.Visibility = Visibility.Collapsed;
                ShowPanel(pnlMaterias);
                _ = CargarMateriasAsync();
            }
        }

        // Editar materia existente
        private async void BtnEditarMateria_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int materiaId)
            {
                try
                {
                    using var client = new HttpClient();
                    var response = await client.GetAsync($"http://localhost:5173/api/Materias/{materiaId}");

                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var materia = JsonConvert.DeserializeObject<dynamic>(json);

                        if (materia != null)
                        {
                            // Llenar formulario con datos existentes
                            _materiaEditandoId = materiaId;
                            txtCodigoMateria.Text = materia.codigo?.ToString() ?? "";
                            txtNombreMateria.Text = materia.nombre?.ToString() ?? "";

                            // Seleccionar carrera en combobox
                            var carrera = materia.carrera?.ToString() ?? "";
                            if (cbCarreraMateria != null)
                            {
                                foreach (ComboBoxItem item in cbCarreraMateria.Items)
                                {
                                    if (item.Content?.ToString() == carrera)
                                    {
                                        cbCarreraMateria.SelectedItem = item;
                                        break;
                                    }
                                }
                            }

                            // Cargar paralelos
                            _paralelosTemporales.Clear();
                            if (materia.paralelos != null)
                            {
                                foreach (var paralelo in materia.paralelos)
                                {
                                    _paralelosTemporales.Add(new ParaleloUI
                                    {
                                        Numero = paralelo.numero?.ToString() ?? "",
                                        Aula = paralelo.aula?.ToString() ?? "",
                                        Docente = paralelo.docente?.ToString() ?? ""
                                    });
                                }
                            }
                            ActualizarListaParalelos();

                            // Mostrar formulario
                            ShowPanel(pnlNuevaMateria);

                            // Cambiar título
                            if (this.FindName("txtTituloMateria") is TextBlock titulo)
                            {
                                titulo.Text = "✏️ Editar Materia";
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show("Error al cargar la materia para editar", "Error",
                                      MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Eliminar materia
        private async void BtnEliminarMateria_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int materiaId)
            {
                var result = MessageBox.Show("¿Estás seguro de eliminar esta materia? Esta acción no se puede deshacer.",
                                           "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using var client = new HttpClient();
                        var response = await client.DeleteAsync($"http://localhost:5173/api/Materias/{materiaId}");

                        if (response.IsSuccessStatusCode)
                        {
                            MessageBox.Show("✅ Materia eliminada correctamente", "Éxito",
                                          MessageBoxButton.OK, MessageBoxImage.Information);
                            await CargarMateriasAsync();
                        }
                        else
                        {
                            var error = await response.Content.ReadAsStringAsync();
                            MessageBox.Show($"Error al eliminar materia: {error}", "Error",
                                          MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}", "Error",
                                      MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        // FIN MATERIAS

        //PERMISOS Y RECUPERATORIOS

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
                var request = new { DirectorId = 1, Observaciones = "Aprobado por administración" };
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
                var request = new { DirectorId = 1, Observaciones = "Rechazado por administración" };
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

        // ============================================
        // GESTIÓN DE RECUPERATORIOS
        // ============================================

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

        private async Task CargarDocentesParaRecuperatorio()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{API_BASE_URL}/Usuarios/all");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var usuarios = JsonConvert.DeserializeObject<List<UsuarioView>>(json) ?? new List<UsuarioView>();

                    var docentes = usuarios.Where(u => u.Rol?.ToLower() == "docente").ToList();

                    if (cbDocenteRecuperatorio != null)
                    {
                        cbDocenteRecuperatorio.ItemsSource = docentes;
                        cbDocenteRecuperatorio.DisplayMemberPath = "NombreCompleto";
                        cbDocenteRecuperatorio.SelectedValuePath = "Id";
                    }
                }

                // Cargar permisos aprobados para asociar
                var permisosResponse = await _httpClient.GetAsync($"{API_BASE_URL}/Permisos");
                if (permisosResponse.IsSuccessStatusCode)
                {
                    var json = await permisosResponse.Content.ReadAsStringAsync();
                    var permisos = JsonConvert.DeserializeObject<List<PermisoDto>>(json) ?? new List<PermisoDto>();

                    var permisosAprobados = permisos
                        .Where(p => p.Estado == "Aprobado")
                        .Select(p => new {
                            Id = p.Id,
                            Display = $"Permiso #{p.Id} - {p.Docente?.NombreCompleto} ({p.FechaInicio:dd/MM})"
                        })
                        .ToList();

                    if (cbPermisoRecuperatorio != null)
                    {
                        cbPermisoRecuperatorio.ItemsSource = permisosAprobados;
                        cbPermisoRecuperatorio.DisplayMemberPath = "Display";
                        cbPermisoRecuperatorio.SelectedValuePath = "Id";
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando docentes: {ex.Message}");
            }
        }

        private async void BtnCrearRecuperatorio_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validaciones
                if (cbDocenteRecuperatorio?.SelectedValue == null)
                {
                    MessageBox.Show("Seleccione un docente", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (dpFechaRecuperatorio?.SelectedDate == null)
                {
                    MessageBox.Show("Seleccione una fecha", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtAulaRecuperatorio?.Text))
                {
                    MessageBox.Show("Ingrese el aula", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Parsear horas
                if (!TimeSpan.TryParse(txtHoraInicioRecuperatorio?.Text, out var horaInicio))
                {
                    MessageBox.Show("Formato de hora inicio inválido (HH:mm)", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!TimeSpan.TryParse(txtHoraFinRecuperatorio?.Text, out var horaFin))
                {
                    MessageBox.Show("Formato de hora fin inválido (HH:mm)", "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var request = new
                {
                    PermisoId = cbPermisoRecuperatorio?.SelectedValue ?? 0,
                    DocenteId = (int)cbDocenteRecuperatorio.SelectedValue,
                    FechaRecuperatorio = dpFechaRecuperatorio.SelectedDate.Value,
                    HoraInicio = horaInicio,
                    HoraFin = horaFin,
                    Aula = txtAulaRecuperatorio.Text,
                    Observaciones = txtObservacionesRecuperatorio?.Text ?? ""
                };

                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{API_BASE_URL}/Recuperatorios", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Recuperatorio programado correctamente", "Éxito",
                                  MessageBoxButton.OK, MessageBoxImage.Information);

                    // Limpiar formulario
                    cbDocenteRecuperatorio.SelectedIndex = -1;
                    cbPermisoRecuperatorio.SelectedIndex = -1;
                    dpFechaRecuperatorio.SelectedDate = null;
                    txtAulaRecuperatorio.Clear();
                    txtHoraInicioRecuperatorio.Text = "08:00";
                    txtHoraFinRecuperatorio.Text = "10:00";
                    txtObservacionesRecuperatorio.Clear();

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
                MessageBox.Show($"Error al crear recuperatorio: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
                var json = JsonConvert.SerializeObject("Cancelado por administración");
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

        //FIN PERMISOS Y RECUPERATORIOS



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

                if (dpFechaInicioFormPermiso?.SelectedDate == null)
                {
                    MessageBox.Show("⚠️ Seleccione la fecha de inicio", "Campo requerido",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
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

        private async Task CargarUsuariosAsync()
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                var resp = await client.GetAsync("http://localhost:5173/api/Usuarios/all");
                if (!resp.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error al cargar usuarios: {resp.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var json = await resp.Content.ReadAsStringAsync();
                var usuarios = JsonConvert.DeserializeObject<List<UsuarioView>>(json) ?? new List<UsuarioView>();

                if (dataGridUsuarios != null)
                {
                    dataGridUsuarios.ItemsSource = usuarios;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cargando usuarios: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnActualizarUsuarios_Click(object sender, RoutedEventArgs e)
        {
            await CargarUsuariosAsync();
            MessageBox.Show("Usuarios actualizados", "Actualizado", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void BtnGuardarUsuarios_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dataGridUsuarios?.ItemsSource is IEnumerable<UsuarioView> usuarios)
                {
                    using var client = new HttpClient();
                    foreach (var u in usuarios)
                    {
                        var update = new { NombreCompleto = u.NombreCompleto, Rol = u.Rol, Activo = u.Activo };
                        var json = JsonConvert.SerializeObject(update);
                        var content = new StringContent(json, Encoding.UTF8, "application/json");
                        var resp = await client.PutAsync($"http://localhost:5173/api/Usuarios/update/{u.Id}", content);
                        if (!resp.IsSuccessStatusCode)
                        {
                            var err = await resp.Content.ReadAsStringAsync();
                            MessageBox.Show($"Error actualizando usuario {u.Username}: {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }

                    MessageBox.Show("Cambios guardados correctamente", "Guardado", MessageBoxButton.OK, MessageBoxImage.Information);
                    await CargarUsuariosAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error guardando usuarios: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAbrirRegistro_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = new RegisterWindow();
            registerWindow.Show();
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
}