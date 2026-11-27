using System;
using System.Collections.Generic;
using System.Globalization;
using System.Speech.Synthesis;
using SesUygulamasi.Modeller;

namespace SesUygulamasi.Servisler
{
    public class MetinOkuyucu : IDisposable
    {
        private readonly SpeechSynthesizer sentezleyici = new SpeechSynthesizer();
        private string okunanMetin = "";

        public OkumaDurumu Durum { get; private set; } = OkumaDurumu.Hazir;

        public event Action DurumDegisti;
        public event Action<int, int> KelimeOkunuyor;
        public event Action<bool> OkumaBitti;

        public MetinOkuyucu()
        {
            sentezleyici.SpeakProgress += Sentezleyici_SpeakProgress;
            sentezleyici.SpeakCompleted += Sentezleyici_SpeakCompleted;
            sentezleyici.SetOutputToDefaultAudioDevice();
        }

        public List<string> Sesler()
        {
            List<string> sesler = new List<string>();
            foreach (InstalledVoice ses in sentezleyici.GetInstalledVoices())
            {
                if (ses.Enabled)
                {
                    sesler.Add(ses.VoiceInfo.Name + " (" + ses.VoiceInfo.Culture.Name + ")");
                }
            }
            return sesler;
        }

        public int TurkceSesSirasi()
        {
            List<string> sesler = Sesler();
            for (int i = 0; i < sesler.Count; i++)
            {
                if (sesler[i].Contains("(tr-TR)"))
                {
                    return i;
                }
            }
            return sesler.Count > 0 ? 0 : -1;
        }

        public void SesSec(string sesYazisi)
        {
            string ad = sesYazisi.Substring(0, sesYazisi.LastIndexOf(" ("));
            sentezleyici.SelectVoice(ad);
        }

        public int Hiz
        {
            get { return sentezleyici.Rate; }
            set { sentezleyici.Rate = value; }
        }

        public int SesSeviyesi
        {
            get { return sentezleyici.Volume; }
            set { sentezleyici.Volume = value; }
        }

        public void Oku(string metin)
        {
            if (Durum != OkumaDurumu.Hazir)
            {
                return;
            }

            okunanMetin = metin;
            sentezleyici.SpeakAsync(metin);
            DurumuDegistir(OkumaDurumu.Okunuyor);
        }

        public void Duraklat()
        {
            if (Durum == OkumaDurumu.Okunuyor)
            {
                sentezleyici.Pause();
                DurumuDegistir(OkumaDurumu.Duraklatildi);
            }
        }

        public void DevamEt()
        {
            if (Durum == OkumaDurumu.Duraklatildi)
            {
                sentezleyici.Resume();
                DurumuDegistir(OkumaDurumu.Okunuyor);
            }
        }

        public void Durdur()
        {
            if (Durum == OkumaDurumu.Duraklatildi)
            {
                sentezleyici.Resume();
            }
            sentezleyici.SpeakAsyncCancelAll();
        }

        public void WavOlarakKaydet(string metin, string dosyaYolu)
        {
            try
            {
                sentezleyici.SetOutputToWaveFile(dosyaYolu);
                sentezleyici.Speak(metin);
            }
            finally
            {
                sentezleyici.SetOutputToDefaultAudioDevice();
            }
        }

        private void Sentezleyici_SpeakProgress(object sender, SpeakProgressEventArgs e)
        {
            if (e.CharacterPosition >= 0 && e.CharacterPosition + e.CharacterCount <= okunanMetin.Length)
            {
                KelimeOkunuyor?.Invoke(e.CharacterPosition, e.CharacterCount);
            }
        }

        private void Sentezleyici_SpeakCompleted(object sender, SpeakCompletedEventArgs e)
        {
            DurumuDegistir(OkumaDurumu.Hazir);
            OkumaBitti?.Invoke(e.Cancelled);
        }

        private void DurumuDegistir(OkumaDurumu yeniDurum)
        {
            Durum = yeniDurum;
            DurumDegisti?.Invoke();
        }

        public void Dispose()
        {
            sentezleyici.SpeakAsyncCancelAll();
            sentezleyici.Dispose();
        }
    }
}
