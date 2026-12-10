using System;
using System.Security.Cryptography;

namespace KurerskayaSluzhba_kp_FR
{
    internal static class Paroli
    {
        public static string SozdatKhesh(string parol)
        {
            byte[] sol = new byte[16];
            using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(sol);
            using (var algoritm = new Rfc2898DeriveBytes(parol, sol, 210000, HashAlgorithmName.SHA256))
                return "pbkdf2-sha256$210000$" + Convert.ToBase64String(sol) + "$" +
                    Convert.ToBase64String(algoritm.GetBytes(32));
        }
        public static bool Proverit(string parol, string khesh)
        {
            if (string.IsNullOrEmpty(khesh)) return false;
            var chasti = khesh.Split('$');
            int iteracii;
            if (chasti.Length != 4 || chasti[0] != "pbkdf2-sha256" ||
                !int.TryParse(chasti[1], out iteracii) || iteracii <= 0 || iteracii > 1000000)
                return false;
            try
            {
                var etalon = Convert.FromBase64String(chasti[3]);
                if (etalon.Length != 32) return false;
                using (var algoritm = new Rfc2898DeriveBytes(parol, Convert.FromBase64String(chasti[2]),
                    iteracii, HashAlgorithmName.SHA256))
                {
                    var rezultat = algoritm.GetBytes(etalon.Length);
                    int raznica = 0;
                    for (int i = 0; i < etalon.Length; i++) raznica |= rezultat[i] ^ etalon[i];
                    return raznica == 0;
                }
            }
            catch (FormatException) { return false; }
            catch (ArgumentException) { return false; }
        }
    }
}
