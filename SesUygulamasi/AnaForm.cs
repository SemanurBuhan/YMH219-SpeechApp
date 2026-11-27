using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SesUygulamasi.Modeller;
using SesUygulamasi.Servisler;

namespace SesUygulamasi
{
    public partial class AnaForm : Form
    {
        private const string OrnekMetin = "Merhaba! Bu uygulama yazdığınız metni sesli okuyabilir ve mikrofondan söylediklerinizi yazıya çevirebilir. " +
            "Okuma sırasında okunan kelime sarı renkle işaretlenir.";

        private static readonly Color HazirRengi = Color.FromArgb(127, 140, 141);
        private static readonly Color OkumaRengi = Color.FromArgb(39, 174, 96);
        private static readonly Color DuraklamaRengi = Color.FromArgb(230, 126, 34);

        private MetinOkuyucu okuyucu;
        private int sonVurguBaslangic = -1;
        private int sonVurguUzunluk;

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
        }

        private void AnaForm_Shown(object sender, EventArgs e)
        {
            SesleriYukle();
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

        private void AnaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (okuyucu != null)
            {
                okuyucu.Dispose();
            }
        }
    }
}
