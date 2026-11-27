using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using SesUygulamasi.Modeller;
using SesUygulamasi.Servisler;
using SesUygulamasi.Yardimcilar;

namespace SesUygulamasi
{
    public partial class AnaForm : Form
    {
        private const string OrnekMetin = "Merhaba! Bu uygulama yazdığınız metni sesli okuyabilir ve mikrofondan söylediklerinizi yazıya çevirebilir. " +
            "Okuma sırasında okunan kelime sarı renkle işaretlenir.";

        private static readonly Color HazirRengi = Color.FromArgb(127, 140, 141);
        private static readonly Color OkumaRengi = Color.FromArgb(39, 174, 96);
        private static readonly Color DuraklamaRengi = Color.FromArgb(230, 126, 34);
        private static readonly Color DinlemeRengi = Color.FromArgb(192, 57, 43);
        private static readonly Color YuklemeRengi = Color.FromArgb(52, 120, 246);

        private MetinOkuyucu okuyucu;
        private int sonVurguBaslangic = -1;
        private int sonVurguUzunluk;
        private const string ModelIndirmeAdresi = "https://alphacephei.com/vosk/models";

        private readonly KonusmaTanima tanima = new KonusmaTanima();
        private readonly List<TanimaKaydi> tanimaKayitlari = new List<TanimaKaydi>();
        private bool modelYukleniyor;
        private bool mikrofonVar;

        public AnaForm()
        {
            InitializeComponent();
            rtbMetin.Text = OrnekMetin;
            btnOku.Click += BtnOku_Click;
            btnDuraklat.Click += BtnDuraklat_Click;
            btnDurdur.Click += BtnDurdur_Click;
            btnTemizle.Click += BtnTemizle_Click;
            btnMetinAc.Click += BtnMetinAc_Click;
            btnWavKaydet.Click += BtnWavKaydet_Click;
            cmbSesler.SelectedIndexChanged += CmbSesler_SelectedIndexChanged;
            trkHiz.ValueChanged += TrkHiz_ValueChanged;
            trkSeviye.ValueChanged += TrkSeviye_ValueChanged;
            Shown += AnaForm_Shown;
            FormClosing += AnaForm_FormClosing;
            btnModelSec.Click += BtnModelSec_Click;
            btnDinle.Click += BtnDinle_Click;
            btnDinlemeDurdur.Click += BtnDinlemeDurdur_Click;
            btnYaziTemizle.Click += BtnYaziTemizle_Click;
            btnYaziKaydet.Click += BtnYaziKaydet_Click;
            btnAktar.Click += BtnAktar_Click;
            tanima.KismiSonuc += Tanima_KismiSonuc;
            tanima.CumleTanindi += Tanima_CumleTanindi;
            tanima.SesSeviyesi += Tanima_SesSeviyesi;
            tanima.DinlemeBitti += Tanima_DinlemeBitti;
        }

        private void AnaForm_Shown(object sender, EventArgs e)
        {
            SesleriYukle();
            MikrofonlariYukle();
            KayitliModeliYukle();
            AktifIslemiGoster();
        }

        private void SesleriYukle()
        {
            try
            {
                okuyucu = new MetinOkuyucu();
                okuyucu.DurumDegisti += Okuyucu_DurumDegisti;
                okuyucu.KelimeOkunuyor += Okuyucu_KelimeOkunuyor;
                okuyucu.OkumaBitti += Okuyucu_OkumaBitti;

                List<string> sesler = okuyucu.Sesler();
                cmbSesler.Items.Clear();
                foreach (string ses in sesler)
                {
                    cmbSesler.Items.Add(ses);
                }

                if (sesler.Count == 0)
                {
                    OkumaKullanilamaz("Bilgisayarda yüklü bir okuma sesi bulunamadı.");
                    return;
                }
                cmbSesler.SelectedIndex = okuyucu.TurkceSesSirasi();
            }
            catch (Exception ex)
            {
                okuyucu = null;
                OkumaKullanilamaz("Konuşma servisi başlatılamadı: " + ex.Message);
            }
        }

        private void OkumaKullanilamaz(string neden)
        {
            btnOku.Enabled = false;
            btnWavKaydet.Enabled = false;
            cmbSesler.Enabled = false;
            lblBilgi.Text = neden;
            MessageBox.Show(neden + "\n\nWindows Ayarlar > Zaman ve dil > Konuşma bölümünden bir ses paketi yükleyebilirsiniz.",
                "Metin Okuma Kullanılamıyor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void BtnOku_Click(object sender, EventArgs e)
        {
            string metin = rtbMetin.Text.Trim();
            if (metin.Length == 0)
            {
                MessageBox.Show("Okunacak bir metin yazın.", "Metin Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                rtbMetin.Focus();
                return;
            }

            try
            {
                VurguyuTemizle();
                okuyucu.Oku(rtbMetin.Text);
                lblBilgi.Text = "Metin okunuyor...";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Metin okunamadı. Ses çıkışınızı (hoparlör/kulaklık) kontrol edin.\n\nAyrıntı: " + ex.Message,
                    "Okuma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDuraklat_Click(object sender, EventArgs e)
        {
            if (okuyucu.Durum == OkumaDurumu.Okunuyor)
            {
                okuyucu.Duraklat();
                lblBilgi.Text = "Okuma duraklatıldı. Devam etmek için \"Devam Et\" butonuna basın.";
            }
            else if (okuyucu.Durum == OkumaDurumu.Duraklatildi)
            {
                okuyucu.DevamEt();
                lblBilgi.Text = "Metin okunuyor...";
            }
        }

        private void BtnDurdur_Click(object sender, EventArgs e)
        {
            okuyucu.Durdur();
        }

        private void BtnTemizle_Click(object sender, EventArgs e)
        {
            if (okuyucu != null && okuyucu.Durum != OkumaDurumu.Hazir)
            {
                okuyucu.Durdur();
            }
            rtbMetin.Clear();
            rtbMetin.Focus();
            lblBilgi.Text = "Okuma alanı temizlendi.";
        }

        private void BtnMetinAc_Click(object sender, EventArgs e)
        {
            if (dlgMetinAc.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                rtbMetin.Text = File.ReadAllText(dlgMetinAc.FileName);
                lblBilgi.Text = Path.GetFileName(dlgMetinAc.FileName) + " açıldı.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dosya açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnWavKaydet_Click(object sender, EventArgs e)
        {
            string metin = rtbMetin.Text.Trim();
            if (metin.Length == 0)
            {
                MessageBox.Show("Kaydedilecek bir metin yazın.", "Metin Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (okuyucu.Durum != OkumaDurumu.Hazir)
            {
                MessageBox.Show("Önce devam eden okumayı durdurun.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            dlgKaydet.Filter = "WAV ses dosyası|*.wav";
            dlgKaydet.FileName = "okunan_metin_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".wav";
            if (dlgKaydet.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                okuyucu.WavOlarakKaydet(metin, dlgKaydet.FileName);
                lblBilgi.Text = "Ses dosyası kaydedildi: " + Path.GetFileName(dlgKaydet.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ses dosyası kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void CmbSesler_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (okuyucu == null || cmbSesler.SelectedItem == null)
            {
                return;
            }

            try
            {
                okuyucu.SesSec(cmbSesler.SelectedItem.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Bu ses seçilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void TrkHiz_ValueChanged(object sender, EventArgs e)
        {
            lblHiz.Text = "Hız: " + trkHiz.Value;
            if (okuyucu != null)
            {
                okuyucu.Hiz = trkHiz.Value;
            }
        }

        private void TrkSeviye_ValueChanged(object sender, EventArgs e)
        {
            lblSeviye.Text = "Ses seviyesi: " + trkSeviye.Value;
            if (okuyucu != null)
            {
                okuyucu.SesSeviyesi = trkSeviye.Value;
            }
        }

        private void Okuyucu_DurumDegisti()
        {
            ArayuzdeCalistir(AktifIslemiGoster);
        }

        private void Okuyucu_KelimeOkunuyor(int baslangic, int uzunluk)
        {
            ArayuzdeCalistir(() =>
            {
                VurguyuTemizle();
                if (baslangic + uzunluk <= rtbMetin.TextLength)
                {
                    rtbMetin.Select(baslangic, uzunluk);
                    rtbMetin.SelectionBackColor = Color.FromArgb(255, 235, 59);
                    sonVurguBaslangic = baslangic;
                    sonVurguUzunluk = uzunluk;
                    rtbMetin.Select(baslangic, 0);
                }
            });
        }

        private void Okuyucu_OkumaBitti(bool iptalEdildi)
        {
            ArayuzdeCalistir(() =>
            {
                VurguyuTemizle();
                lblBilgi.Text = iptalEdildi ? "Okuma durduruldu." : "Okuma tamamlandı.";
            });
        }

        private void VurguyuTemizle()
        {
            if (sonVurguBaslangic >= 0 && sonVurguBaslangic + sonVurguUzunluk <= rtbMetin.TextLength)
            {
                rtbMetin.Select(sonVurguBaslangic, sonVurguUzunluk);
                rtbMetin.SelectionBackColor = Color.White;
                rtbMetin.Select(rtbMetin.TextLength, 0);
            }
            sonVurguBaslangic = -1;
        }

        private void AktifIslemiGoster()
        {
            OkumaDurumu durum = okuyucu == null ? OkumaDurumu.Hazir : okuyucu.Durum;
            bool okumaVar = okuyucu != null;

            btnOku.Enabled = okumaVar && durum == OkumaDurumu.Hazir;
            btnDuraklat.Enabled = durum != OkumaDurumu.Hazir;
            btnDurdur.Enabled = durum != OkumaDurumu.Hazir;
            btnDuraklat.Text = durum == OkumaDurumu.Duraklatildi ? "▶  Devam Et" : "❚❚  Duraklat";
            rtbMetin.ReadOnly = durum != OkumaDurumu.Hazir;
            cmbSesler.Enabled = okumaVar && durum == OkumaDurumu.Hazir;
            btnWavKaydet.Enabled = okumaVar && durum == OkumaDurumu.Hazir;
            btnMetinAc.Enabled = durum == OkumaDurumu.Hazir;

            bool dinliyor = tanima.Dinliyor;
            btnDinle.Enabled = !dinliyor && !modelYukleniyor;
            btnDinlemeDurdur.Enabled = dinliyor;
            btnModelSec.Enabled = !dinliyor && !modelYukleniyor;
            cmbMikrofonlar.Enabled = !dinliyor;

            string yazi;
            Color renk;
            if (durum == OkumaDurumu.Okunuyor)
            {
                yazi = "Aktif işlem: Metin sesli okunuyor...";
                renk = OkumaRengi;
            }
            else if (durum == OkumaDurumu.Duraklatildi)
            {
                yazi = "Aktif işlem: Okuma duraklatıldı";
                renk = DuraklamaRengi;
            }
            else
            {
                yazi = "Aktif işlem: Yok (hazır)";
                renk = HazirRengi;
            }

            if (modelYukleniyor)
            {
                yazi = "Aktif işlem: Konuşma modeli yükleniyor...";
                renk = YuklemeRengi;
            }
            if (dinliyor)
            {
                yazi = "Aktif işlem: Dinleniyor... (konuşmaya başlayabilirsiniz)";
                if (durum == OkumaDurumu.Okunuyor)
                {
                    yazi = "Aktif işlem: Dinleniyor ve metin okunuyor";
                }
                else if (durum == OkumaDurumu.Duraklatildi)
                {
                    yazi = "Aktif işlem: Dinleniyor (okuma duraklatıldı)";
                }
                renk = DinlemeRengi;
            }
            lblAktif.Text = yazi;
            lblAktif.BackColor = renk;
        }

        private void ArayuzdeCalistir(Action islem)
        {
            if (InvokeRequired)
            {
                BeginInvoke(islem);
            }
            else
            {
                islem();
            }
        }

        private void MikrofonlariYukle()
        {
            cmbMikrofonlar.Items.Clear();
            try
            {
                foreach (string mikrofon in KonusmaTanima.Mikrofonlar())
                {
                    cmbMikrofonlar.Items.Add(mikrofon);
                }
            }
            catch (Exception ex)
            {
                lblBilgi.Text = "Mikrofonlar listelenemedi: " + ex.Message;
            }

            if (cmbMikrofonlar.Items.Count > 0)
            {
                cmbMikrofonlar.SelectedIndex = 0;
                mikrofonVar = true;
            }
            else
            {
                cmbMikrofonlar.Items.Add("Mikrofon bulunamadı");
                cmbMikrofonlar.SelectedIndex = 0;
                mikrofonVar = false;
            }
        }

        private async void KayitliModeliYukle()
        {
            string klasor = KonusmaTanima.ModelKlasorunuBul(AyarDeposu.ModelKlasoruOku());
            if (klasor == null)
            {
                klasor = KonusmaTanima.ModelKlasorunuBul(Path.Combine(Application.StartupPath, "model"));
            }

            if (klasor == null)
            {
                ModelDurumunuYaz("Model: seçilmedi", false);
                return;
            }
            await ModeliYukleAsync(klasor, false);
        }

        private async Task ModeliYukleAsync(string klasor, bool hataGoster)
        {
            modelYukleniyor = true;
            ModelDurumunuYaz("Model yükleniyor: " + Path.GetFileName(klasor), true);
            AktifIslemiGoster();

            try
            {
                await tanima.ModelYukleAsync(klasor);
                AyarDeposu.ModelKlasoruKaydet(klasor);
                ModelDurumunuYaz("Model hazır: " + Path.GetFileName(klasor), true);
                lblBilgi.Text = "Konuşma modeli yüklendi. \"Dinlemeye Başla\" ile konuşabilirsiniz.";
            }
            catch (Exception ex)
            {
                ModelDurumunuYaz("Model yüklenemedi", false);
                if (hataGoster)
                {
                    MessageBox.Show("Konuşma tanıma modeli yüklenemedi:\n" + ex.Message, "Model Hatası",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                modelYukleniyor = false;
                AktifIslemiGoster();
            }
        }

        private void ModelDurumunuYaz(string metin, bool iyi)
        {
            lblModel.Text = metin;
            lblModel.ForeColor = iyi ? Color.FromArgb(39, 174, 96) : Color.FromArgb(192, 57, 43);
        }

        private async void BtnModelSec_Click(object sender, EventArgs e)
        {
            if (dlgModelKlasoru.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            string klasor = KonusmaTanima.ModelKlasorunuBul(dlgModelKlasoru.SelectedPath);
            if (klasor == null)
            {
                MessageBox.Show("Seçilen klasör bir Vosk modeli değil. Model klasörünün içinde \"final.mdl\" dosyası olmalı.\n\n" +
                    "Türkçe modeli (vosk-model-small-tr-0.3) indirip zip dosyasını çıkardıktan sonra o klasörü seçin.",
                    "Geçersiz Model Klasörü", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            await ModeliYukleAsync(klasor, true);
        }

        private void BtnDinle_Click(object sender, EventArgs e)
        {
            if (!mikrofonVar)
            {
                MessageBox.Show("Bilgisayarda mikrofon bulunamadı. Bir mikrofon takıp programı yeniden açın.",
                    "Mikrofon Yok", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!tanima.ModelHazir)
            {
                DialogResult cevap = MessageBox.Show("Konuşma tanıma için Türkçe Vosk modeli gerekli ve henüz yüklenmedi.\n\n" +
                    "1) vosk-model-small-tr-0.3 modelini indirin\n" +
                    "2) zip dosyasını bir klasöre çıkarın\n" +
                    "3) \"Model Klasörü Seç\" ile o klasörü seçin\n\n" +
                    "İndirme sayfası açılsın mı?", "Model Bulunamadı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (cevap == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = ModelIndirmeAdresi, UseShellExecute = true });
                }
                return;
            }

            try
            {
                tanima.Baslat(cmbMikrofonlar.SelectedIndex);
                lblBilgi.Text = "Dinleniyor... Konuşmayı bitirince \"Durdur\" butonuna basın.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Mikrofona erişilemedi.\n\n" +
                    "- Mikrofonun takılı olduğundan emin olun.\n" +
                    "- Windows Ayarlar > Gizlilik ve güvenlik > Mikrofon bölümünden masaüstü uygulamalarına izin verin.\n" +
                    "- Mikrofonu kullanan başka bir program varsa kapatın.\n\n" +
                    "Ayrıntı: " + ex.Message, "Mikrofon Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            AktifIslemiGoster();
        }

        private void BtnDinlemeDurdur_Click(object sender, EventArgs e)
        {
            tanima.Durdur();
            btnDinlemeDurdur.Enabled = false;
            lblBilgi.Text = "Dinleme durduruluyor...";
        }

        private void Tanima_KismiSonuc(string metin)
        {
            lblAnlik.Text = metin.Length > 0 ? "Duyulan: " + metin + "..." : "";
        }

        private void Tanima_CumleTanindi(string cumle)
        {
            string yazilacak = char.ToUpper(cumle[0]) + cumle.Substring(1) + ". ";
            rtbYazi.AppendText(yazilacak);
            rtbYazi.ScrollToCaret();

            TanimaKaydi kayit = new TanimaKaydi(cumle);
            tanimaKayitlari.Add(kayit);
            lstGecmis.Items.Insert(0, kayit.ToString());
            lblAnlik.Text = "";
        }

        private void Tanima_SesSeviyesi(int seviye)
        {
            prgSesSeviyesi.Value = Math.Max(0, Math.Min(100, seviye));
        }

        private void Tanima_DinlemeBitti(string hata)
        {
            AktifIslemiGoster();
            if (hata != null)
            {
                lblBilgi.Text = "Mikrofon kaydı beklenmedik şekilde durdu.";
                MessageBox.Show("Mikrofon kaydı durdu:\n" + hata + "\n\nMikrofon çıkarılmış olabilir.", "Mikrofon Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                lblBilgi.Text = "Dinleme durduruldu.";
            }
        }

        private void BtnYaziTemizle_Click(object sender, EventArgs e)
        {
            rtbYazi.Clear();
            lstGecmis.Items.Clear();
            tanimaKayitlari.Clear();
            lblAnlik.Text = "";
            lblBilgi.Text = "Yazı alanı temizlendi.";
        }

        private void BtnYaziKaydet_Click(object sender, EventArgs e)
        {
            if (rtbYazi.TextLength == 0)
            {
                MessageBox.Show("Kaydedilecek yazı yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            dlgKaydet.Filter = "Metin dosyası|*.txt";
            dlgKaydet.FileName = "konusma_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
            if (dlgKaydet.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> satirlar = new List<string>();
                satirlar.Add(rtbYazi.Text.Trim());
                satirlar.Add("");
                satirlar.Add("Tanınan cümleler:");
                foreach (TanimaKaydi kayit in tanimaKayitlari)
                {
                    satirlar.Add(kayit.ToString());
                }
                File.WriteAllLines(dlgKaydet.FileName, satirlar);
                lblBilgi.Text = "Yazı kaydedildi: " + Path.GetFileName(dlgKaydet.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnAktar_Click(object sender, EventArgs e)
        {
            if (rtbYazi.TextLength == 0)
            {
                return;
            }
            if (okuyucu != null && okuyucu.Durum != OkumaDurumu.Hazir)
            {
                MessageBox.Show("Önce devam eden okumayı durdurun.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            rtbMetin.Text = rtbYazi.Text.Trim();
            lblBilgi.Text = "Tanınan yazı okuma alanına aktarıldı, \"Oku\" ile sesli dinleyebilirsiniz.";
        }

        private void AnaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (okuyucu != null)
            {
                okuyucu.Dispose();
            }
            tanima.Dispose();
        }
    }
}
