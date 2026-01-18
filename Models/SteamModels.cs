using System.Globalization;
using System.Text.Json.Serialization;

namespace SteamMarketScreener.Models
{
    public class SkinOpportunity
    {
        public string NomeSkin { get; set; } = string.Empty;
        public string ImagemUrl { get; set; } = string.Empty;
        public string LinkMarket { get; set; } = string.Empty;

        // Preços Instantâneos
        public decimal PrecoVendaAtual { get; set; }
        public decimal BuyOrderAlvo { get; set; }

        // Swing Trade (Médias)
        public decimal MediaMinimosSemanal { get; set; }
        public decimal MediaMaximosSemanal { get; set; }

        // Listas para exibir os valores usados no cálculo
        public List<decimal> ListaPrecosMinimosUsados { get; set; } = new();
        public List<decimal> ListaPrecosMaximosUsados { get; set; } = new();

        public bool IsExpanded { get; set; } = false;

        // --- CÁLCULO UNIFICADO (SWING TRADE) ---
        // Preço de Venda (Topo) - 15% taxa - Preço de Compra (Fundo)
        public decimal LucroSwingEstimado => (MediaMaximosSemanal * 0.85m) - MediaMinimosSemanal;

        // Helper para saber se vale a pena
        public bool ValeApena => LucroSwingEstimado > 0;

        // Variação Volatilidade
        public string VolatilidadeFormatada
        {
            get
            {
                if (MediaMinimosSemanal == 0) return "-";
                var vol = ((MediaMaximosSemanal / MediaMinimosSemanal) - 1) * 100;
                return $"{vol:F1}%";
            }
        }
    }

    public class SteamSearchResponse
    {
        [JsonPropertyName("success")] public bool Success { get; set; }
        [JsonPropertyName("total_count")] public int TotalCount { get; set; }
        [JsonPropertyName("results")] public List<SteamItemRaw>? Results { get; set; }
    }

    public class SteamItemRaw
    {
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("hash_name")] public string HashName { get; set; } = string.Empty;
        [JsonPropertyName("sell_price_text")] public string SellPriceText { get; set; } = string.Empty;
        [JsonPropertyName("asset_description")] public AssetDescription? AssetDescription { get; set; }
    }

    public class AssetDescription
    {
        [JsonPropertyName("icon_url")] public string IconUrl { get; set; } = string.Empty;
    }

    public class DadosAnaliseCache
    {
        public decimal BuyOrderAlvo { get; set; }
        public decimal MediaMinimos { get; set; }
        public decimal MediaMaximos { get; set; }
        public List<decimal> ListaMinimos { get; set; } = new();
        public List<decimal> ListaMaximos { get; set; } = new();
        public DateTime DataAnalise { get; set; }
    }
}