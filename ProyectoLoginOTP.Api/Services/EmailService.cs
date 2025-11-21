using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace ProyectoLoginOTP.Api.Services
{
    public class EmailService
    {
        private readonly string _smtpServer;
        private readonly int _smtpPort;
        private readonly string _fromEmail;
        private readonly string _password;
        private readonly string _senderName;
        private readonly bool _enableSsl;

        public EmailService(IConfiguration configuration)
        {
            var emailSettings = configuration.GetSection("EmailSettings");
            _smtpServer = emailSettings["SmtpServer"] ?? "smtp.gmail.com";
            _smtpPort = int.Parse(emailSettings["SmtpPort"] ?? "587");
            _fromEmail = emailSettings["SenderEmail"] ?? "segundosemestreproyecto00@gmail.com";
            _password = emailSettings["AppPassword"] ?? "ghmd yvjq gdqy bpaf";
            _senderName = emailSettings["SenderName"]?.ToString() ?? "Proyecto Login OTP";
            _enableSsl = bool.Parse(emailSettings["EnableSsl"] ?? "true");
        }
        public void SendOtpEmail(string toEmail, string otp, string subject = "Código de Verificación", string bodyTemplate = null)
        {
            var defaultBody = CreateBeautifulEmail(
                "Utiliza el siguiente código para verificar tu identidad en el sistema:",
                otp,
                subject
            );

            var body = bodyTemplate != null ?
                CreateBeautifulEmail(bodyTemplate, otp, subject) :
                defaultBody;

            SendEmail(toEmail, subject, body, true);
        }

        private string CreateBeautifulEmail(string customMessage, string otp, string subject)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #FF6B35, #FF8E53);
            margin: 0;
            padding: 20px;
        }}
        .container {{
            max-width: 500px;
            margin: 0 auto;
            background: white;
            border-radius: 20px;
            overflow: hidden;
            box-shadow: 0 10px 30px rgba(255, 107, 53, 0.3);
        }}
        .header {{
            background: #FF6B35;
            padding: 30px;
            text-align: center;
        }}
        .logo {{
            font-size: 32px;
            font-weight: bold;
            color: white;
            margin-bottom: 10px;
        }}
        .subtitle {{
            color: rgba(255, 255, 255, 0.9);
            font-size: 16px;
        }}
        .content {{
            padding: 40px 30px;
            text-align: center;
        }}
        .otp-code {{
            background: #FFF5F5;
            border: 2px dashed #FF6B35;
            border-radius: 15px;
            padding: 25px;
            margin: 25px 0;
            font-size: 42px;
            font-weight: bold;
            color: #FF6B35;
            letter-spacing: 8px;
        }}
        .message {{
            color: #333;
            font-size: 16px;
            line-height: 1.6;
            margin-bottom: 25px;
        }}
        .warning {{
            background: #FFF3E0;
            border-left: 4px solid #FF9800;
            padding: 15px;
            border-radius: 8px;
            margin: 20px 0;
            text-align: left;
            font-size: 14px;
        }}
        .footer {{
            background: #2C2C2C;
            color: white;
            padding: 20px;
            text-align: center;
            font-size: 12px;
        }}
        .button {{
            display: inline-block;
            background: #FF6B35;
            color: white;
            padding: 12px 25px;
            text-decoration: none;
            border-radius: 25px;
            font-weight: bold;
            margin: 15px 0;
            border: none;
            cursor: pointer;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <div class='logo'>🏫 UNIFRANZ</div>
            <div class='subtitle'>Sistema de Control Académico</div>
        </div>
        
        <div class='content'>
            <h2 style='color: #333; margin-bottom: 20px;'>🔐 {subject}</h2>
            
            <div class='message'>
                {customMessage}
            </div>
            
            <div class='otp-code'>{otp}</div>
            
            <div class='warning'>
                <strong>⚠️ Importante:</strong><br>
                • Este código expirará en 10 minutos<br>
                • No compartas este código con nadie<br>
                • Si no solicitaste este código, ignora este mensaje
            </div>
        </div>
        
        <div class='footer'>
            © 2025 UNIFRANZ - Sistema de Control Académico<br>
            Este es un mensaje automático, por favor no respondas a este email
        </div>
    </div>
</body>
</html>";
        }

        private void SendEmail(string toEmail, string subject, string body, bool isHtml = false)
        {
            try
            {
                var smtpClient = new SmtpClient(_smtpServer)
                {
                    Port = _smtpPort,
                    Credentials = new NetworkCredential(_fromEmail, _password),
                    EnableSsl = _enableSsl,
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_fromEmail, _senderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml,
                };

                mailMessage.To.Add(toEmail);

                smtpClient.Send(mailMessage);
                Console.WriteLine($"✅ Email enviado a: {toEmail}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error enviando email a {toEmail}: {ex.Message}");
                throw;
            }
        }

        public void SendWelcomeEmail(string toEmail, string username, string temporaryPassword)
        {
            var subject = "👋 ¡Bienvenido al Sistema UNIFRANZ!";
            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #FF6B35, #FF8E53);
            margin: 0;
            padding: 20px;
        }}
        .container {{
            max-width: 500px;
            margin: 0 auto;
            background: white;
            border-radius: 20px;
            overflow: hidden;
            box-shadow: 0 10px 30px rgba(255, 107, 53, 0.3);
        }}
        .header {{
            background: #FF6B35;
            padding: 30px;
            text-align: center;
        }}
        .logo {{
            font-size: 32px;
            font-weight: bold;
            color: white;
            margin-bottom: 10px;
        }}
        .content {{
            padding: 40px 30px;
            text-align: center;
        }}
        .welcome-badge {{
            background: #4CAF50;
            color: white;
            padding: 10px 20px;
            border-radius: 20px;
            font-weight: bold;
            display: inline-block;
            margin-bottom: 20px;
        }}
        .credentials {{
            background: #FFF5F5;
            border-radius: 10px;
            padding: 20px;
            margin: 20px 0;
            text-align: left;
            border-left: 4px solid #FF6B35;
        }}
        .footer {{
            background: #2C2C2C;
            color: white;
            padding: 20px;
            text-align: center;
            font-size: 12px;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <div class='logo'>🏫 UNIFRANZ</div>
            <div class='subtitle'>¡Tu cuenta ha sido creada!</div>
        </div>
        
        <div class='content'>
            <div class='welcome-badge'>¡BIENVENIDO!</div>
            <h2 style='color: #333;'>Hola {username}</h2>
            <p style='color: #666; line-height: 1.6;'>
                Tu cuenta ha sido registrada en el Sistema de Control Académico UNIFRANZ.
                Utiliza las siguientes credenciales para acceder:
            </p>
            
            <div class='credentials'>
                <strong>👤 Usuario:</strong> {username}<br>
                <strong>🔑 Contraseña Temporal:</strong> {temporaryPassword}
            </div>
            
            <div class='warning'>
                <strong>⚠️ Importante:</strong><br>
                • Cambia tu contraseña después del primer acceso<br>
                • Guarda esta información en un lugar seguro<br>
                • No compartas tus credenciales con nadie
            </div>
        </div>
        
        <div class='footer'>
            © 2024 UNIFRANZ - Sistema de Control Académico
        </div>
    </div>
</body>
</html>";

            SendEmail(toEmail, subject, body, true);
        }

        // Método específico para recuperación de contraseña
        public void SendPasswordRecoveryEmail(string toEmail, string otp)
        {
            var subject = "🔐 Recuperación de Contraseña";
            var bodyTemplate = "Ingresa este código en tu aplicación para recuperar tu contraseña:";

            SendOtpEmail(toEmail, otp, subject, bodyTemplate);
        }
    }
}