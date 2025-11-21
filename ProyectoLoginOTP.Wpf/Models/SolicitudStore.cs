using System.Collections.Generic;
using System.Linq;

namespace ProyectoLoginOTP.Wpf.Models
{
    public static class SolicitudStore
    {
        private static readonly List<SolicitudPermiso> _solicitudes = new();
        private static int _nextId = 1;
        private static readonly object _lock = new();

        public static SolicitudPermiso Add(SolicitudPermiso s)
        {
            lock (_lock)
            {
                s.Id = _nextId++;
                _solicitudes.Add(s);
                return s;
            }
        }

        public static IEnumerable<SolicitudPermiso> GetAll()
        {
            lock (_lock) { return _solicitudes.ToList(); }
        }

        public static IEnumerable<SolicitudPermiso> GetPendientes()
        {
            lock (_lock) { return _solicitudes.Where(x => x.Estado == "Pendiente").ToList(); }
        }

        public static IEnumerable<SolicitudPermiso> GetAprobadas()
        {
            lock (_lock) { return _solicitudes.Where(x => x.Estado == "Aprobado").ToList(); }
        }

        public static SolicitudPermiso? GetById(int id)
        {
            lock (_lock) { return _solicitudes.FirstOrDefault(x => x.Id == id); }
        }

        public static void Update(SolicitudPermiso s)
        {
            lock (_lock)
            {
                var idx = _solicitudes.FindIndex(x => x.Id == s.Id);
                if (idx >= 0) _solicitudes[idx] = s;
            }
        }

        public static void Remove(int id)
        {
            lock (_lock)
            {
                var item = _solicitudes.FirstOrDefault(x => x.Id == id);
                if (item != null) _solicitudes.Remove(item);
            }
        }
    }
}