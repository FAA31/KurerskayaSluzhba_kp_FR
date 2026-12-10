using System;
using System.Linq;
using KurerskayaSluzhba_kp_FR.Entity;

namespace KurerskayaSluzhba_kp_FR
{
    internal static class Dostup
    {
        public static void ProveritSotrudnika(user61_dbEntities context, int id)
        {
            if (!context.Polzovateli_kp.Any(p => p.id_polzovatelya == id))
                throw new InvalidOperationException("Учётная запись сотрудника недоступна. Войдите заново.");
        }
        public static void ProveritDispetchera(user61_dbEntities context, int id)
        {
            if (!context.Polzovateli_kp.Any(p => p.id_polzovatelya == id && p.id_roli == 2))
                throw new InvalidOperationException("Обработка заявок и клиентов доступна диспетчеру.");
        }
        public static bool Administrator(int id)
        {
            using (var context = new user61_dbEntities())
                return context.Polzovateli_kp.Any(p => p.id_polzovatelya == id && p.id_roli == 1);
        }
        public static void ProveritAdministratora(user61_dbEntities context, int id)
        {
            if (!context.Polzovateli_kp.Any(p => p.id_polzovatelya == id && p.id_roli == 1))
                throw new InvalidOperationException("Это действие доступно администратору.");
        }
    }
}
