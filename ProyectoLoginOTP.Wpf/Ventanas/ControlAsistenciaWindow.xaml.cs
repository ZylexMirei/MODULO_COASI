using ProyectoLoginOTP.Wpf.Models;
using ProyectoLoginOTP.Wpf.Ventanas;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class ControlAsistenciaWindow : Window
    {
        private List<Asistencia>? _todasAsistencias;

        public ControlAsistenciaWindow(string username)
        {
            InitializeComponent();
            InitializeUserInfo(username);
            CargarAsistencias();
        }

        private void InitializeUserInfo(string username)
        {
            if (txtUserInfo != null)
                txtUserInfo.Text = $"{username} (Control Asistencia)";
        }

        private void CargarAsistencias()
        {
            try
            {
                _todasAsistencias = AsistenciaData.GetAsistenciasDeHoy();

                if (dataGridAsistencias != null)
                    dataGridAsistencias.ItemsSource = _todasAsistencias;

                ActualizarEstadisticasAsistencias();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar asistencias: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadisticasAsistencias()
        {
            if (_todasAsistencias == null) return;

            try
            {
                if (txtTotalDocentes != null)
                    txtTotalDocentes.Text = _todasAsistencias.Count.ToString();

                if (txtPresentes != null)
                    txtPresentes.Text = _todasAsistencias.Count(a => a.Estado == "Presente").ToString();

                if (txtTardes != null)
                    txtTardes.Text = _todasAsistencias.Count(a => a.Estado == "Tarde").ToString();

                if (txtAusentes != null)
                    txtAusentes.Text = _todasAsistencias.Count(a => a.Estado == "Ausente").ToString();

                if (txtLicencias != null)
                    txtLicencias.Text = _todasAsistencias.Count(a => a.Estado == "Licencia").ToString();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en estadísticas de asistencia: {ex.Message}");
            }
        }

        private void FiltrarAsistencias(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_todasAsistencias == null) return;

                var asistenciasFiltradas = _todasAsistencias.AsEnumerable();

                // Filtrar por bloque
                if (cbBloqueAsistencia?.SelectedItem is ComboBoxItem bloqueItem &&
                    bloqueItem.Content?.ToString() != "Todos")
                {
                    var bloqueSeleccionado = bloqueItem.Content?.ToString();
                    if (bloqueSeleccionado == "Bloque A")
                    {
                        asistenciasFiltradas = asistenciasFiltradas.Where(a =>
                            !a.Aula.Contains("LAB") && !a.Aula.Contains("B-"));
                    }
                    else if (bloqueSeleccionado == "Bloque B")
                    {
                        asistenciasFiltradas = asistenciasFiltradas.Where(a =>
                            a.Aula.Contains("LAB") || a.Aula.Contains("B-"));
                    }
                }

                // Filtrar por estado
                if (cbEstadoAsistencia?.SelectedItem is ComboBoxItem estadoItem &&
                    estadoItem.Content?.ToString() != "Todos")
                {
                    var estadoSeleccionado = estadoItem.Content?.ToString();
                    asistenciasFiltradas = asistenciasFiltradas.Where(a => a.Estado == estadoSeleccionado);
                }

                if (dataGridAsistencias != null)
                    dataGridAsistencias.ItemsSource = asistenciasFiltradas.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al filtrar asistencias: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnActualizarAsistencias_Click(object sender, RoutedEventArgs e)
        {
            CargarAsistencias();
            MessageBox.Show("Asistencias actualizadas correctamente", "Actualizado",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnRegistroMasivo_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Funcionalidad de registro masivo próximamente", "Registro Masivo",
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

        // Añadir manejador que simula persistencia y actualiza métricas
        private void BtnGuardarCambios_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Implementa persistencia al API si la añades más adelante.
                ActualizarEstadisticasAsistencias();
                MessageBox.Show("Cambios guardados (simulado). Implementa persistencia a la API para guardar permanentemente.", "Guardado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error guardando cambios: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}