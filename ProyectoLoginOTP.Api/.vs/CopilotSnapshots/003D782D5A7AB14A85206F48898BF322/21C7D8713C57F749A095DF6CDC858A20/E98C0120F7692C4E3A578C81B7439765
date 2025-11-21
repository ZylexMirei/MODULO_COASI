using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Cryptography;

namespace ProyectoLoginOTP.Api.Services
{
    public class OtpService
    {
        private readonly ConcurrentDictionary<string, (string Otp, DateTime Expiry)> _storage = new();

        private string NormalizeKey(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

        public string GenerateOtp(string email)
        {
            var key = NormalizeKey(email);
            // Use cryptographic RNG to generate 6-digit code
            var bytes = new byte[4];
            RandomNumberGenerator.Fill(bytes);
            var value = Math.Abs(BitConverter.ToInt32(bytes, 0)) % 900000 + 100000; // 100000..999999
            var otp = value.ToString("D6");
            var expiry = DateTime.UtcNow.AddMinutes(10);
            _storage[key] = (otp, expiry);
            Console.WriteLine($"🔐 OTP NUMÉRICO GENERADO: {key} -> {otp} (expira {expiry:u})");
            return otp;
        }

        // Nuevo: OTP alfanumérico para recuperación (más seguro y con más tiempo)
        public string GenerateAlphaOtp(string email, int length = 8)
        {
            var key = NormalizeKey(email);
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789abcdefghjkmnpqrstuvwxyz";
            var rnd = RandomNumberGenerator.Create();
            var buffer = new byte[length];
            var otpChars = new char[length];
            rnd.GetBytes(buffer);
            for (int i = 0; i < length; i++)
            {
                otpChars[i] = chars[buffer[i] % chars.Length];
            }
            var otp = new string(otpChars);
            var expiry = DateTime.UtcNow.AddMinutes(20);
            _storage[key] = (otp, expiry);
            Console.WriteLine($"🔐 OTP ALFA GENERADO: {key} -> {otp} (expira {expiry:u})");
            return otp;
        }

        public bool VerifyOtp(string email, string otp)
        {
            var key = NormalizeKey(email);
            Console.WriteLine($"🔍 VERIFICANDO OTP: {key} -> {otp}");
            if (string.IsNullOrEmpty(otp))
            {
                Console.WriteLine("❌ OTP vacío");
                return false;
            }

            if (_storage.TryGetValue(key, out var data))
            {
                if (DateTime.UtcNow <= data.Expiry && data.Otp == otp.Trim())
                {
                    _storage.TryRemove(key, out _);
                    Console.WriteLine("✅ OTP VÁLIDO - Removido");
                    return true;
                }
                else
                {
                    Console.WriteLine($"❌ OTP inválido o expirado (stored: {data.Otp} expires: {data.Expiry:u})");
                }
            }
            else
            {
                Console.WriteLine("❌ No existe OTP almacenado para este email");
            }
            return false;
        }
    }
}