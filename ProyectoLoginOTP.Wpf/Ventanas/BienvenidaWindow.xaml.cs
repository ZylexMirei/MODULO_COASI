using System.Windows;
using ProyectoLoginOTP.Wpf;


namespace ProyectoLoginOTP.Wpf.Ventanas
{
    public partial class BienvenidaWindow : Window
    {
        private string _userRole;
        private string _username;

        public BienvenidaWindow(string username, string role)
        {
            InitializeComponent();
            _username = username;
            _userRole = role;
            txtMensaje.Text = $"¡Bienvenido, {username}!";
            ConfigurarBotonSegunRol();
        }

        // Constructor por defecto (por si acaso)
        public BienvenidaWindow()
        {
            InitializeComponent();
            _username = "Usuario";
            _userRole = "user";
            txtMensaje.Text = "¡Bienvenido!";
            ConfigurarBotonSegunRol();
        }

        private void ConfigurarBotonSegunRol()
        {
            switch ((_userRole ?? string.Empty).ToLower())
            {
                case "admin":
                    btnContinuar.Content = "Continuar al Panel Admin";
                    break;
                case "docente":
                    btnContinuar.Content = "Continuar al Panel Docente";
                    break;
                case "director":
                case "jefecarrera":
                    btnContinuar.Content = "Continuar al Panel Director";
                    break;
                case "control_aulas":
                case "control":
                    btnContinuar.Content = "Continuar al Control de Aulas";
                    break;
                default:
                    btnContinuar.Content = "Continuar al Panel";
                    break;
            }
        }

        private void BtnContinuar_Click(object sender, RoutedEventArgs e)
        {
            switch ((_userRole ?? string.Empty).ToLower())
            {
                case "admin":
                    AdminWindow adminWindow = new AdminWindow(_username, _userRole ?? string.Empty);
                    adminWindow.Show();
                    this.Close();
                    break;

                case "docente":
                    DocenteWindow docenteWindow = new DocenteWindow(_username, _userRole ?? string.Empty);
                    docenteWindow.Show();
                    MessageBox.Show("Redirigiendo al Panel Docente");
                    this.Close();
                    break;

                case "director":
                case "jefecarrera":
                    DirectorWindow directorWindow = new DirectorWindow(_username, _userRole ?? string.Empty);
                    directorWindow.Show();
                    this.Close();
                    break;

                case "control_asistencia":
                case "control":
                    MessageBox.Show("Redirigiendo al Control de Aulas");
                    this.Close();
                    break;

                default:
                    MessageBox.Show("Rol no reconocido");
                    this.Close();
                    break;
            }
        }
    }
}