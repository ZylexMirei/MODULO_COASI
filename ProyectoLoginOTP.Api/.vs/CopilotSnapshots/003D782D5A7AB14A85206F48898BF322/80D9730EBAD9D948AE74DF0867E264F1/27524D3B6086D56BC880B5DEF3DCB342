using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProyectoLoginOTP.Wpf.Services
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;

        public ApiClient(string? baseUrl = null)
        {
            // Prefer HTTPS on API port 7158
            _baseUrl = (baseUrl ?? "https://localhost:7158/api").TrimEnd('/');

            // If using loopback HTTPS in development, allow untrusted dev certificates so HttpClient can connect.
            HttpMessageHandler handler = new HttpClientHandler();
            try
            {
                if (Uri.TryCreate(_baseUrl, UriKind.Absolute, out var uri) && uri.IsLoopback && uri.Scheme == "https")
                {
                    var httpHandler = new HttpClientHandler
                    {
                        // avoid using system proxy for local dev which can cause request sending errors
                        UseProxy = false
                    };
                    httpHandler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
                    handler = httpHandler;
                }
                else if (Uri.TryCreate(_baseUrl, UriKind.Absolute, out uri) && uri.IsLoopback)
                {
                    // For loopback HTTP also disable proxy to avoid proxy-related send errors in some environments
                    var httpHandler = new HttpClientHandler { UseProxy = false };
                    handler = httpHandler;
                }
            }
            catch
            {
                // ignore and use default handler
            }

            _httpClient = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        public async Task<LoginResponse> LoginAsync(string username, string password)
        {
            try
            {
                var payload = new { Username = username, Password = password };
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var url = $"{_baseUrl}/Usuarios/login";
                var resp = await _httpClient.PostAsync(url, content);
                var responseContent = await resp.Content.ReadAsStringAsync();
                Debug.WriteLine($"LOGIN {resp.StatusCode} - {responseContent}");

                if (!resp.IsSuccessStatusCode)
                    return new LoginResponse { Success = false, Mensaje = $"Error: {resp.StatusCode} - {responseContent}" };

                var result = JsonSerializer.Deserialize<LoginResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return result ?? new LoginResponse { Success = false, Mensaje = "Respuesta inválida" };
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);

                // If initial attempt over HTTPS failed and base url is https loopback, try HTTP fallback
                try
                {
                    if (_baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        var altBase = "http://" + _baseUrl.Substring("https://".Length);
                        using var fallbackClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };
                        var payload = new { Username = username, Password = password };
                        var json = JsonSerializer.Serialize(payload);
                        using var content = new StringContent(json, Encoding.UTF8, "application/json");
                        var url = $"{altBase}/Usuarios/login";
                        var resp = await fallbackClient.PostAsync(url, content);
                        var responseContent = await resp.Content.ReadAsStringAsync();
                        Debug.WriteLine($"LOGIN FALLBACK {resp.StatusCode} - {responseContent}");

                        if (!resp.IsSuccessStatusCode)
                            return new LoginResponse { Success = false, Mensaje = $"Error fallback: {resp.StatusCode} - {responseContent}" };

                        var result = JsonSerializer.Deserialize<LoginResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        return result ?? new LoginResponse { Success = false, Mensaje = "Respuesta inválida (fallback)" };
                    }
                }
                catch (Exception ex2)
                {
                    Debug.WriteLine(ex2);
                    // Return combined message
                    return new LoginResponse { Success = false, Mensaje = $"{ex.Message} | Fallback: {ex2.Message}" };
                }

                return new LoginResponse { Success = false, Mensaje = ex.Message };
            }
        }
    }

    public class LoginResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        // Aceptar ambas variantes que podría enviar la API: "role" o "rol"
        [JsonPropertyName("role")]
        public string RoleRaw { get; set; } = string.Empty;

        [JsonPropertyName("rol")]
        public string RolRaw { get; set; } = string.Empty;

        // Normalizar y exponer Rol para el resto del código
        [JsonIgnore]
        public string Rol
        {
            get
            {
                var r = !string.IsNullOrWhiteSpace(RoleRaw) ? RoleRaw : RolRaw;
                if (string.IsNullOrWhiteSpace(r)) return "docente";
                r = r.Trim().ToLowerInvariant();
                r = r.Replace(" ", "").Replace("-", "").Replace("_", "");
                return r;
            }
        }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = "Usuario";

        [JsonPropertyName("usuarioId")]
        public int UsuarioId { get; set; }

        // Puede venir como "message" o "mensaje" según API; PropertyNameCaseInsensitive ya ayuda.
        [JsonPropertyName("message")]
        public string Mensaje { get; set; } = string.Empty;

        [JsonPropertyName("requiereCambioPassword")]
        public bool RequiereCambioPassword { get; set; }
    }
}