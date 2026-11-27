using System.Text.Json;

namespace SesUygulamasi.Yardimcilar
{
    public static class VoskSonucu
    {
        public static string MetniAl(string json, string alanAdi)
        {
            try
            {
                using (JsonDocument belge = JsonDocument.Parse(json))
                {
                    JsonElement alan;
                    if (belge.RootElement.TryGetProperty(alanAdi, out alan))
                    {
                        return (alan.GetString() ?? "").Trim();
                    }
                }
            }
            catch (JsonException)
            {
            }
            return "";
        }
    }
}
