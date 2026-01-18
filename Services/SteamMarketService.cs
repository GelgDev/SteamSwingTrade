using Microsoft.Extensions.Caching.Memory;
using SteamMarketScreener.Enums;
using SteamMarketScreener.Models;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace SteamMarketScreener.Services
{
    public class SteamMarketService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;

        public SteamMarketService(IHttpClientFactory httpClientFactory, IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
        }

        public async Task<List<SkinOpportunity>> SearchSkinsAsync(
            List<WeaponType> weapons,
            List<SkinCondition> wears,
            List<SkinQuality> qualities, // MUDOU: Lista de qualidades
            int start,
            decimal taxaDolar)
        {
            var client = _httpClientFactory.CreateClient("SteamClient");

            // Passa a lista de qualidades para a URL
            string url = BuildSearchUrl(weapons, wears, qualities, start);

            try
            {
                var response = await client.GetFromJsonAsync<SteamSearchResponse>(url);

                if (response == null || response.Results == null)
                    return new List<SkinOpportunity>();

                var opportunities = new List<SkinOpportunity>();

                foreach (var item in response.Results)
                {
                    decimal sellPrice = ParseSteamPrice(item.SellPriceText, taxaDolar);

                    opportunities.Add(new SkinOpportunity
                    {
                        NomeSkin = item.HashName,
                        ImagemUrl = $"https://community.cloudflare.steamstatic.com/economy/image/{item.AssetDescription?.IconUrl}/62x62",
                        PrecoVendaAtual = sellPrice,
                        LinkMarket = $"https://steamcommunity.com/market/listings/730/{Uri.EscapeDataString(item.HashName)}",
                        BuyOrderAlvo = 0
                    });
                }

                return opportunities;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro na busca: {ex.Message}");
                return new List<SkinOpportunity>();
            }
        }

        private string BuildSearchUrl(List<WeaponType> weapons, List<SkinCondition> wears, List<SkinQuality> qualities, int start)
        {
            var sb = new StringBuilder($"market/search/render/?query=&start={start}&count=100&search_descriptions=0&sort_column=price&sort_dir=asc&appid=730&norender=1&currency=7");

            // 1. FILTRO DE QUALIDADE (StatTrak, Souvenir, Normal)
            foreach (var q in qualities)
            {
                string tag = q switch
                {
                    SkinQuality.Normal => "tag_normal",
                    SkinQuality.StatTrak => "tag_strange",
                    SkinQuality.Souvenir => "tag_tournament",
                    _ => ""
                };
                if (!string.IsNullOrEmpty(tag)) sb.Append($"&category_730_Quality[]={tag}");
            }

            // 2. FILTRO DE ARMAS
            foreach (var w in weapons)
            {
                string tag = w switch
                {
                    WeaponType.Ak47 => "tag_weapon_ak47",
                    WeaponType.M4a1s => "tag_weapon_m4a1_silencer",
                    WeaponType.M4a4 => "tag_weapon_m4a1",
                    WeaponType.Awp => "tag_weapon_awp",
                    WeaponType.Glock => "tag_weapon_glock",
                    WeaponType.UspS => "tag_weapon_usp_silencer",
                    _ => ""
                };
                if (!string.IsNullOrEmpty(tag)) sb.Append($"&category_730_Weapon[]={tag}");
            }

            // 3. FILTRO DE DESGASTE
            foreach (var wear in wears)
            {
                sb.Append($"&category_730_Exterior[]=tag_WearCategory{(int)wear}");
            }

            return sb.ToString();
        }

        // ... [MANTENHA OS MÉTODOS ABAIXO IGUAIS AO ARQUIVO ANTERIOR] ...
        // ParseSteamPrice, AnalisarSkinCompletaAsync, ProcessarHistorico, GetHistogramBuyOrderAsync
        // (Copie eles do arquivo anterior para não ficar gigante aqui, eles não mudaram)

        private decimal ParseSteamPrice(string priceText, decimal taxaDolar)
        {
            if (string.IsNullOrEmpty(priceText)) return 0;
            try
            {
                if (priceText.Contains("$") && !priceText.Contains("R$"))
                {
                    string clean = Regex.Replace(priceText, @"[^\d\.]", "").Trim();
                    if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal valorDolar))
                        return valorDolar * taxaDolar;
                }
                string cleanBR = Regex.Replace(priceText, @"[^\d,]", "").Trim();
                return decimal.Parse(cleanBR, new CultureInfo("pt-BR"));
            }
            catch { return 0; }
        }

        public async Task AnalisarSkinCompletaAsync(SkinOpportunity skin, decimal taxaDolar)
        {
            string cacheKey = $"analise_{skin.NomeSkin}";
            if (_cache.TryGetValue(cacheKey, out DadosAnaliseCache? dadosCache))
            {
                if (dadosCache != null)
                {
                    skin.BuyOrderAlvo = dadosCache.BuyOrderAlvo;
                    skin.MediaMinimosSemanal = dadosCache.MediaMinimos;
                    skin.MediaMaximosSemanal = dadosCache.MediaMaximos;
                    skin.ListaPrecosMinimosUsados = dadosCache.ListaMinimos;
                    skin.ListaPrecosMaximosUsados = dadosCache.ListaMaximos;
                    return;
                }
            }
            try
            {
                var client = _httpClientFactory.CreateClient("SteamClient");
                string html = await client.GetStringAsync(skin.LinkMarket);
                var matchId = Regex.Match(html, @"Market_LoadOrderSpread\(\s*(\d+)");
                if (matchId.Success && long.TryParse(matchId.Groups[1].Value, out long nameId))
                {
                    skin.BuyOrderAlvo = await GetHistogramBuyOrderAsync(nameId);
                    if (skin.BuyOrderAlvo > 0) skin.BuyOrderAlvo += 0.01m;
                }
                var matchHistory = Regex.Match(html, @"var line1\s*=\s*(\[\[.*?\]\]);");
                if (matchHistory.Success)
                {
                    ProcessarHistorico(skin, matchHistory.Groups[1].Value, taxaDolar);
                }
                var dadosParaSalvar = new DadosAnaliseCache
                {
                    BuyOrderAlvo = skin.BuyOrderAlvo,
                    MediaMinimos = skin.MediaMinimosSemanal,
                    MediaMaximos = skin.MediaMaximosSemanal,
                    ListaMinimos = skin.ListaPrecosMinimosUsados,
                    ListaMaximos = skin.ListaPrecosMaximosUsados,
                    DataAnalise = DateTime.UtcNow
                };
                _cache.Set(cacheKey, dadosParaSalvar, TimeSpan.FromHours(2));
            }
            catch (Exception ex) { Console.WriteLine($"Erro na análise: {ex.Message}"); }
        }

        private void ProcessarHistorico(SkinOpportunity skin, string jsonHistory, decimal taxaDolar)
        {
            try
            {
                var historyData = System.Text.Json.JsonSerializer.Deserialize<List<List<object>>>(jsonHistory);
                if (historyData == null || !historyData.Any()) return;
                DateTime dataLimite = DateTime.UtcNow.AddDays(-7);
                var vendasSemana = historyData.Select(x => {
                    string dataStr = x[0].ToString() ?? "";
                    string precoStr = x[1].ToString() ?? "0";
                    var matchData = Regex.Match(dataStr, @"([a-zA-Z]{3} \d{1,2} \d{4} \d{1,2})");
                    if (matchData.Success && DateTime.TryParseExact(matchData.Value, "MMM d yyyy H", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dataVenda))
                    {
                        if (dataVenda < dataLimite) return 0;
                    }
                    else return 0;
                    if (decimal.TryParse(precoStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p))
                    {
                        if (skin.PrecoVendaAtual > 0 && p < (skin.PrecoVendaAtual * 0.25m)) return p * taxaDolar;
                        return p;
                    }
                    return 0m;
                }).Where(p => p > 0).ToList();
                if (!vendasSemana.Any()) return;
                var sorted = vendasSemana.OrderBy(x => x).ToList();
                int count = sorted.Count;
                List<decimal> listaMinimos;
                if (count >= 15) listaMinimos = sorted.Take(13).Skip(3).Take(10).ToList();
                else listaMinimos = sorted.Take(10).ToList();
                skin.MediaMinimosSemanal = listaMinimos.Any() ? listaMinimos.Average() : 0;
                skin.ListaPrecosMinimosUsados = listaMinimos;
                List<decimal> listaMaximos;
                if (count >= 15) listaMaximos = sorted.OrderByDescending(x => x).Take(13).Skip(3).Take(10).ToList();
                else listaMaximos = sorted.OrderByDescending(x => x).Take(10).ToList();
                skin.MediaMaximosSemanal = listaMaximos.Any() ? listaMaximos.Average() : 0;
                skin.ListaPrecosMaximosUsados = listaMaximos;
            }
            catch (Exception ex) { Console.WriteLine($"Erro processando histórico: {ex.Message}"); }
        }

        private async Task<decimal> GetHistogramBuyOrderAsync(long nameId)
        {
            var client = _httpClientFactory.CreateClient("SteamClient");
            string url = $"market/itemordershistogram?country=BR&language=portuguese&currency=7&item_nameid={nameId}&two_factor=0";
            var node = await client.GetFromJsonAsync<JsonNode>(url);
            var graph = node?["buy_order_graph"]?.AsArray();
            if (graph != null && graph.Count > 0)
            {
                string priceStr = graph[0]?[0]?.ToString() ?? "0";
                if (decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price)) return price;
            }
            return 0;
        }
    }
}