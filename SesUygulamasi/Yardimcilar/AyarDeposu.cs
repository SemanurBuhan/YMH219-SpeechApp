using System;
using System.IO;

namespace SesUygulamasi.Yardimcilar
{
    public static class AyarDeposu
    {
        private static readonly string AyarDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SesUygulamasi", "model_klasoru.txt");

        public static string ModelKlasoruOku()
        {
            try
            {
                return File.Exists(AyarDosyasi) ? File.ReadAllText(AyarDosyasi).Trim() : null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        public static void ModelKlasoruKaydet(string klasor)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi));
                File.WriteAllText(AyarDosyasi, klasor);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
