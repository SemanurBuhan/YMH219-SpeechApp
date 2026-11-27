using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;
using SesUygulamasi.Yardimcilar;
using Vosk;

namespace SesUygulamasi.Servisler
{
    public class KonusmaTanima : IDisposable
    {
        private const int OrneklemeHizi = 16000;

        private readonly object kilit = new object();
        private readonly SynchronizationContext arayuz;
        private Model model;
        private VoskRecognizer tanici;
        private WaveInEvent mikrofon;

        public bool ModelHazir => model != null;
        public bool Dinliyor { get; private set; }

        public event Action<string> KismiSonuc;
        public event Action<string> CumleTanindi;
        public event Action<int> SesSeviyesi;
        public event Action<string> DinlemeBitti;

        public KonusmaTanima()
        {
            arayuz = SynchronizationContext.Current;
            Vosk.Vosk.SetLogLevel(-1);
        }

        public static string ModelKlasorunuBul(string secilenKlasor)
        {
            if (string.IsNullOrEmpty(secilenKlasor) || !Directory.Exists(secilenKlasor))
            {
                return null;
            }
            if (ModelKlasoruMu(secilenKlasor))
            {
                return secilenKlasor;
            }
            foreach (string altKlasor in Directory.GetDirectories(secilenKlasor))
            {
                if (ModelKlasoruMu(altKlasor))
                {
                    return altKlasor;
                }
            }
            return null;
        }

        private static bool ModelKlasoruMu(string klasor)
        {
            return File.Exists(Path.Combine(klasor, "final.mdl")) || File.Exists(Path.Combine(klasor, "am", "final.mdl"));
        }

        public async Task ModelYukleAsync(string klasor)
        {
            Model yeniModel = await Task.Run(() => new Model(klasor));
            if (model != null)
            {
                model.Dispose();
            }
            model = yeniModel;
        }

        public static List<string> Mikrofonlar()
        {
            List<string> liste = new List<string>();
            for (int i = 0; i < WaveInEvent.DeviceCount; i++)
            {
                liste.Add(WaveInEvent.GetCapabilities(i).ProductName);
            }
            return liste;
        }

        public void Baslat(int mikrofonNo)
        {
            if (model == null)
            {
                throw new InvalidOperationException("Konuşma tanıma modeli yüklenmedi. Önce \"Model Klasörü Seç\" ile Türkçe modeli seçin.");
            }
            if (WaveInEvent.DeviceCount == 0)
            {
                throw new InvalidOperationException("Bilgisayarda kullanılabilir bir mikrofon bulunamadı.");
            }

            tanici = new VoskRecognizer(model, OrneklemeHizi);
            mikrofon = new WaveInEvent();
            mikrofon.DeviceNumber = mikrofonNo;
            mikrofon.WaveFormat = new WaveFormat(OrneklemeHizi, 16, 1);
            mikrofon.BufferMilliseconds = 100;
            mikrofon.DataAvailable += Mikrofon_DataAvailable;
            mikrofon.RecordingStopped += Mikrofon_RecordingStopped;

            try
            {
                mikrofon.StartRecording();
            }
            catch
            {
                mikrofon.Dispose();
                mikrofon = null;
                tanici.Dispose();
                tanici = null;
                throw;
            }
            Dinliyor = true;
        }

        public void Durdur()
        {
            if (Dinliyor && mikrofon != null)
            {
                mikrofon.StopRecording();
            }
        }

        private void Mikrofon_DataAvailable(object sender, WaveInEventArgs e)
        {
            int seviye = SeviyeHesapla(e.Buffer, e.BytesRecorded);
            ArayuzdeCalistir(() => SesSeviyesi?.Invoke(seviye));

            string cumle = null;
            string kismi = null;
            lock (kilit)
            {
                if (tanici == null)
                {
                    return;
                }
                if (tanici.AcceptWaveform(e.Buffer, e.BytesRecorded))
                {
                    cumle = VoskSonucu.MetniAl(tanici.Result(), "text");
                }
                else
                {
                    kismi = VoskSonucu.MetniAl(tanici.PartialResult(), "partial");
                }
            }

            if (!string.IsNullOrEmpty(cumle))
            {
                ArayuzdeCalistir(() => CumleTanindi?.Invoke(cumle));
            }
            if (kismi != null)
            {
                ArayuzdeCalistir(() => KismiSonuc?.Invoke(kismi));
            }
        }

        private void Mikrofon_RecordingStopped(object sender, StoppedEventArgs e)
        {
            string sonCumle = "";
            lock (kilit)
            {
                if (tanici != null)
                {
                    sonCumle = VoskSonucu.MetniAl(tanici.FinalResult(), "text");
                    tanici.Dispose();
                    tanici = null;
                }
            }

            if (mikrofon != null)
            {
                mikrofon.Dispose();
                mikrofon = null;
            }
            Dinliyor = false;

            string hata = e.Exception == null ? null : e.Exception.Message;
            ArayuzdeCalistir(() =>
            {
                if (sonCumle.Length > 0)
                {
                    CumleTanindi?.Invoke(sonCumle);
                }
                KismiSonuc?.Invoke("");
                SesSeviyesi?.Invoke(0);
                DinlemeBitti?.Invoke(hata);
            });
        }

        private static int SeviyeHesapla(byte[] veri, int uzunluk)
        {
            int enBuyuk = 0;
            for (int i = 0; i + 1 < uzunluk; i += 2)
            {
                int ornek = Math.Abs((int)BitConverter.ToInt16(veri, i));
                if (ornek > enBuyuk)
                {
                    enBuyuk = ornek;
                }
            }
            return Math.Min(100, enBuyuk * 100 / 32768 * 2);
        }

        private void ArayuzdeCalistir(Action islem)
        {
            if (arayuz != null)
            {
                arayuz.Post(durum => islem(), null);
            }
            else
            {
                islem();
            }
        }

        public void Dispose()
        {
            if (mikrofon != null)
            {
                mikrofon.DataAvailable -= Mikrofon_DataAvailable;
                mikrofon.RecordingStopped -= Mikrofon_RecordingStopped;
                mikrofon.StopRecording();
                mikrofon.Dispose();
                mikrofon = null;
            }
            lock (kilit)
            {
                if (tanici != null)
                {
                    tanici.Dispose();
                    tanici = null;
                }
            }
            if (model != null)
            {
                model.Dispose();
                model = null;
            }
        }
    }
}
