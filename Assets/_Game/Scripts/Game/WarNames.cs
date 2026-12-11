using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The names commanders go by online: drawn from the lists in Resources/WarNames.json in the player's language,
    /// or chosen in Options and checked here.
    /// </summary>
    public static class WarNames
    {
        const string HistoryKey = "warNames.recent";
        const char HistorySeparator = '|';

#pragma warning disable 0649
        [Serializable] class Data { public Rules regras; public Chosen validacaoNomeEscolhido; public Portuguese pt; public English en; }
        [Serializable] class Rules { public int maxCaracteres, historicoSemRepetir, tentativas; public Weights pesos; public string sufixoNomeIgual; public Fallback fallback; }
        [Serializable] class Weights { public int A, B, C, D; }
        [Serializable] class Fallback { public string pt, en; }
        [Serializable] class Chosen { public int min, max; public string regex; public string[] reservados; }
        [Serializable] class Word { public string w, g; }
        [Serializable] class Epithet { public string m, f, inv; }
        [Serializable] class Portuguese { public Word[] titulos, pecas, objetos; public Epithet[] epitetos; public string[] elementos; }
        [Serializable] class English { public string[] titles, pieces, epithets, elements, objects; }
#pragma warning restore 0649

        static Data s_data;
        static Regex s_allowed;

        static Data Lists => s_data ??= JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("WarNames").text);
        static Regex Allowed => s_allowed ??= new Regex(Lists.validacaoNomeEscolhido.regex);

        public static int MinLength => Lists.validacaoNomeEscolhido.min;
        public static int MaxLength => Lists.validacaoNomeEscolhido.max;
        /// <summary>Shown after the name of whoever joined a room later under the same name.</summary>
        public static string Suffix => Lists.regras.sufixoNomeIgual;

        static bool InEnglish => !Loc.Language.StartsWith("pt", StringComparison.Ordinal);

        /// <summary>
        /// A new name in the current language, never one of the player's last few nor <paramref name="avoid"/>.
        /// Only names the player goes by are <paramref name="remember"/>ed; examples are not.
        /// </summary>
        public static string Draw(string avoid = null, bool remember = true)
        {
            var rules = Lists.regras;
            var recent = History();
            for (int i = 0; i < rules.tentativas; i++)
            {
                string name = InEnglish ? DrawEnglish() : DrawPortuguese();
                if (name.Length > rules.maxCaracteres || recent.Contains(name) || Same(name, avoid)) continue;
                if (remember) Remember(recent, name);
                return name;
            }
            return InEnglish ? rules.fallback.en : rules.fallback.pt;
        }

        /// <summary>The name to enter a room with: the one chosen in Options, or a new draw.</summary>
        public static string ForRoom()
        {
            var options = GameSettings.Current;
            return options.ChosenName && Problem(options.WarName) == null ? Clean(options.WarName) : Draw();
        }

        public static string Clean(string raw) => Regex.Replace(raw ?? "", @"\s+", " ").Trim();

        /// <summary>The Loc key that says what is wrong with a chosen name, or null when it can be used.</summary>
        public static string Problem(string raw)
        {
            string name = Clean(raw);
            if (name.Length < MinLength) return "ui.options.warName.short";
            if (name.Length > MaxLength) return "ui.options.warName.long";
            if (!Allowed.IsMatch(name)) return "ui.options.warName.chars";
            if (Array.IndexOf(Lists.validacaoNomeEscolhido.reservados, name.ToLowerInvariant()) >= 0)
                return "ui.options.warName.reserved";
            return null;
        }

        /// <summary>A name sent by the other side, or null when it breaks the rules a chosen name follows.</summary>
        public static string Accept(string received) => Problem(received) == null ? Clean(received) : null;

        public static bool Same(string a, string b) =>
            a != null && b != null && string.Equals(Clean(a), Clean(b), StringComparison.OrdinalIgnoreCase);

        static string DrawPortuguese()
        {
            var pt = Lists.pt;
            switch (Formula())
            {
                case 'A':
                {
                    var core = Core(pt);
                    var epithet = Pick(pt.epitetos);
                    string agreed = !string.IsNullOrEmpty(epithet.inv) ? epithet.inv : core.g == "f" ? epithet.f : epithet.m;
                    return core.w + " " + agreed;
                }
                case 'B':
                    return Core(pt).w + " " + Pick(pt.elementos);
                case 'C':
                {
                    var thing = Pick(pt.objetos);
                    return Pick(pt.titulos).w + (thing.g == "f" ? " da " : " do ") + thing.w;
                }
                default:
                    return Pick(pt.pecas).w + " de " + Square();
            }
        }

        static string DrawEnglish()
        {
            var en = Lists.en;
            return Formula() switch
            {
                'A' => Pick(en.epithets) + " " + Core(en),
                'B' => Core(en) + " of " + Pick(en.elements),
                'C' => Pick(en.titles) + " of " + Pick(en.objects),
                _ => Pick(en.pieces) + " of " + Square(),
            };
        }

        static char Formula()
        {
            var w = Lists.regras.pesos;
            int roll = Random.Range(0, w.A + w.B + w.C + w.D);
            return roll < w.A ? 'A' : roll < w.A + w.B ? 'B' : roll < w.A + w.B + w.C ? 'C' : 'D';
        }

        // The core of formulas A and B is a title or a piece, every word equally likely.
        static Word Core(Portuguese pt)
        {
            int i = Random.Range(0, pt.titulos.Length + pt.pecas.Length);
            return i < pt.titulos.Length ? pt.titulos[i] : pt.pecas[i - pt.titulos.Length];
        }

        static string Core(English en)
        {
            int i = Random.Range(0, en.titles.Length + en.pieces.Length);
            return i < en.titles.Length ? en.titles[i] : en.pieces[i - en.titles.Length];
        }

        static T Pick<T>(T[] list) => list[Random.Range(0, list.Length)];

        static string Square() => $"{(char)('A' + Random.Range(0, 8))}{1 + Random.Range(0, 8)}";

        static List<string> History()
        {
            string saved = PlayerPrefs.GetString(HistoryKey, "");
            return saved.Length == 0 ? new List<string>() : new List<string>(saved.Split(HistorySeparator));
        }

        static void Remember(List<string> recent, string name)
        {
            recent.Insert(0, name);
            int keep = Lists.regras.historicoSemRepetir;
            if (recent.Count > keep) recent.RemoveRange(keep, recent.Count - keep);
            PlayerPrefs.SetString(HistoryKey, string.Join(HistorySeparator, recent));
            PlayerPrefs.Save();
        }
    }
}
