using System;
using System.Windows.Forms;

namespace SesUygulamasi
{
    public partial class AnaForm : Form
    {
        private const string OrnekMetin = "Merhaba! Bu uygulama yazdığınız metni sesli okuyabilir ve mikrofondan söylediklerinizi yazıya çevirebilir. " +
            "Okuma sırasında okunan kelime sarı renkle işaretlenir.";

        public AnaForm()
        {
            InitializeComponent();
            rtbMetin.Text = OrnekMetin;
        }
    }
}
