using System;

namespace SesUygulamasi.Modeller
{
    public class TanimaKaydi
    {
        public DateTime Zaman { get; }
        public string Metin { get; }

        public TanimaKaydi(string metin)
        {
            Zaman = DateTime.Now;
            Metin = metin;
        }

        public override string ToString()
        {
            return "[" + Zaman.ToString("HH:mm:ss") + "] " + Metin;
        }
    }
}
