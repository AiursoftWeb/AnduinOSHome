using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class LocalizationQualityTests
{
    private static readonly string[] SupportedCultures =
    [
        "ar-SA", "da-DK", "de-DE", "el-GR", "en-GB", "es-ES", "fi-FI", "fr-FR",
        "hi-IN", "hr-HR", "id-ID", "it-IT", "ja-JP", "ko-KR", "nl-NL", "pl-PL",
        "pt-BR", "pt-PT", "ro-RO", "ru-RU", "sv-SE", "th-TH", "tr-TR", "uk-UA",
        "vi-VN", "zh-CN", "zh-HK", "zh-TW"
    ];

    private static readonly string[] CorePublicViews =
    [
        "Index", "Pro", "Refund", "Terms", "Privacy", "ThankYou", "UnderTheHood", "Trust", "Press"
    ];

    private static readonly string[] CheckedHtmlTags =
    [
        "<span", "</span>", "<a ", "</a>", "<strong", "</strong>", "<code", "</code>"
    ];

    private static readonly Regex PlaceholderRegex = new(@"\{\d+\}", RegexOptions.Compiled);
    private static readonly Regex RazorLocalizerKeyRegex = new(@"Localizer\[""((?:[^""\\]|\\.)*)""(?:,|\])", RegexOptions.Compiled);
    private static readonly Regex KanaRegex = new(@"[\u3040-\u30ff]", RegexOptions.Compiled);
    private static readonly Regex HangulRegex = new(@"[\uac00-\ud7af\u1100-\u11ff\u3130-\u318f]", RegexOptions.Compiled);
    private static readonly Regex CjkRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);
    private static readonly Regex CyrillicRegex = new(@"[\u0400-\u04ff]", RegexOptions.Compiled);
    private static readonly Regex ArabicRegex = new(@"[\u0600-\u06ff]", RegexOptions.Compiled);
    private static readonly Regex SimplifiedOnlyForJaRegex = new(@"[们这为从个时发对说还给进让无经种题该应驱软网码证统备设启检认闭仅虽并录盘]", RegexOptions.Compiled);
    private static readonly Regex SimplifiedOnlyForTcRegex = new(@"[们这为从个时发对会说还给进让将无经种题该应驱软网码证统备设启检认闭仅虽并录盘装]", RegexOptions.Compiled);

    private static readonly Dictionary<string, (Regex Pattern, string Reason)[]> ForbiddenPatternsByCulture = new(StringComparer.OrdinalIgnoreCase)
    {
        ["zh-CN"] =
        [
            (new Regex(@"在线自愈|在线校验自愈|校验自愈", RegexOptions.Compiled),
                "Btrfs online scrub must not be translated as self-healing on single-disk desktop installs")
        ],
        ["zh-HK"] =
        [
            (new Regex(@"[喺嘅嚟啲咗唔咩咁嘢冇乜佢撳]|呢[個啲樣度]|嗰[個啲樣度]|點樣|邊度|鍾意|Cookie 同帳戶|支援票務", RegexOptions.Compiled),
                "Colloquial spoken Cantonese particle or mistranslated ticketing noun in formal Hong Kong written Chinese"),
            (new Regex(@"在線自癒|線上自癒|校驗自癒", RegexOptions.Compiled),
                "Btrfs online scrub must not be translated as self-healing on single-disk desktop installs")
        ],
        ["en-GB"] =
        [
            (new Regex(@"Personvern er ikkje|Instal·lar|Kjøring av apt|Ein Live-USB", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Leaked foreign-language text inside British English (en-GB) resource file")
        ],
        ["de-DE"] =
        [
            (new Regex(@"umzuclassify|Zugriffstagebücher|Telefon-Home-Dienste|Aktivierungsdemon|Nicht-Erstparte-Software", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known AI gibberish or literal mistranslation in German copy")
        ],
        ["fr-FR"] =
        [
            (new Regex(@"s'appliquent a posteriori|abonnement Pro|télémètre système|pour votre convenience", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Inverted legal meaning, subscription error, or English leak in French copy")
        ],
        ["it-IT"] =
        [
            (new Regex(@"abbonamento Pro|Biglietti standard|Biglietti di supporto|per i titolari dei dati|per triare", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Subscription error, GDPR role error, or gibberish in Italian copy")
        ],
        ["pl-PL"] =
        [
            (new Regex(@"Dostępając|Wymyślać, atakować|zapewnić timely|Mogliśmy zaktualizować|górnych potoków|Odesłanie odpowiedzialności", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Non-word, wrong tense/meaning, or English leak in Polish copy")
        ],
        ["pt-BR"] =
        [
            (new Regex(@"atingamos|desbloqueagem|resgatação|Governo e Contato", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Invalid conjugation, non-word, or wrong meaning in Brazilian Portuguese copy")
        ],
        ["pt-PT"] =
        [
            (new Regex(@"partilha consigo metadados|subscrição Pro|faz-no", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Inverted legal meaning, subscription error, or malformed verb in European Portuguese copy")
        ],
        ["zh-TW"] =
        [
            (new Regex(@"此訂閱|履約金資料", RegexOptions.Compiled),
                "Contradictory 'this subscription' wording or mistranslated metadata ('履約金') in zh-TW copy"),
            (new Regex(@"在線自癒|線上自癒|校驗自癒", RegexOptions.Compiled),
                "Btrfs online scrub must not be translated as self-healing on single-disk desktop installs")
        ],
        ["ro-RO"] =
        [
            (new Regex(@"șofer", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslated hardware 'driver' as car driver ('șofer')"),
            (new Regex(@"zid(?:ul)? de protecție", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Literal translation of 'Firewall' instead of standard 'Firewall'"),
            (new Regex(@"^Necesită Instalare$|Sub capot\b|Navegador predeterminat|Mântuitorul|11\.6 Aiciul|casare guest|Política de confidențialitate", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Inverted or absurd AI mistranslation in Romanian copy")
        ],
        ["ar-SA"] =
        [
            (new Regex(@"سائق|سائقات", RegexOptions.Compiled),
                "Mistranslated hardware 'driver' as vehicle driver"),
            (new Regex(@"الحيات\b", RegexOptions.Compiled),
                "Misspelled 'Life' as 'snakes' (الحيات instead of الحياة)"),
            (new Regex(@"سمة USB", RegexOptions.Compiled),
                "Mistranslated 'USB stick' as 'USB theme'"),
            (new Regex(@"\bLUK2\b", RegexOptions.Compiled),
                "Typo 'LUK2' instead of 'LUKS2'"),
            (new Regex(@"محاكي الوعاء", RegexOptions.Compiled),
                "Mistranslated 'Container' as 'pot simulator'"),
            (new Regex(@"مسح فوري لمدة 30", RegexOptions.Compiled),
                "Mistranslated '30-day online scrub' as 'instant wipe for 30 days'"),
            (new Regex(@"\bunidade\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Leaked Portuguese word 'unidade' in Arabic copy"),
            (new Regex(@"يتPaddle|شيطان|شياطين|مملكتنا|اشتراك Pro|المادة 7\(و\)|منع الإساءة العادلة|النسخات المعدلة", RegexOptions.Compiled),
                "Corrupted token, absurd 'daemon'->'devil' translation, wrong statute numeral, or false subscription claim in Arabic copy")
        ],
        ["fi-FI"] =
        [
            (new Regex(@"kuljettaj", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslated hardware 'driver' as vehicle driver ('kuljettaja')"),
            (new Regex(@"palomuri", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Typo 'palomuri' instead of 'palomuuri'"),
            (new Regex(@"näytöllisesti", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Unnatural coinage 'näytöllisesti'"),
            (new Regex(@"kertaluotto", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslated 'One-time purchase' as consumer loan ('Kertaluotto')"),
            (new Regex(@"Levä vaurioitunut|elinkorkosi|Sveitsin huoltosakki|Hupin alla|Linux-kotelo|Katkaisee enintään|Aktivaatiosäteen|eikä estä levyäsi lukitsemasta|Paddlen voimanantaman|Hattu alla|Turvavarrastus|ostopiirtoehdot|EU:n/YK:n|EU:n tai YK:n|Firefox tarjoaa Mozillan|lipunmyyntikvootit|Äitilevyteesi|kerätä ilmaiseksi|ehtoehtoja|ihmisteitse|Ylösturvallisuusallekirjoitetut|Tavoitteenainen", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Absurd or inverted AI mistranslation in Finnish copy")
        ],
        ["id-ID"] =
        [
            (new Regex(@"tembok api|Laluji Pratinjau|Untuk menyalakannya|\bsengkut\b|telepon-ke-rumah", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Literal translation, typo, or gibberish in Indonesian copy")
        ],
        ["vi-VN"] =
        [
            (new Regex(@"ngoại hình|tiêu bản SHA-256|Thương nhân Ghi nhận|PCIe/mã chủ|được chuộc hoặc liên kết", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslation or AI calque in Vietnamese copy")
        ],
        ["el-GR"] =
        [
            (new Regex(@"ληπτών|Τείχος Πυρός|οθονικά οδήγματα|Μονόδρομη αγορά|Μονοεπίπεδη αγορά|Εξάρτητο Λειτουργικό|κακό οδήγηση|Προσοχή Τύπου|Φυσικού Θαλάμου|Λinux|\bproviennent\b|Δημόσια πρόβα|πλήρη πρόβλεψη|οθόνη αποστολής|görüntείτε|αυτοξενοδοχούμενη|Καθεραιδίων|την άνοιξη επίσημων|τις διαφθορές|συνδρομή Pro|ελέγχου επισκέπτη|λήψη σε λειτουργία dd|αυτόχθονης πύλης", RegexOptions.Compiled),
                "Known AI mistranslation or foreign leak in Greek UI copy")
        ],
        ["hr-HR"] =
        [
            (new Regex(@"povraći|Gladan i poznat|Vaša radna ploča|nikada neće otključati|Javna pretraga|prijenosni računalnik|službene izdaje|kôdnu kôdnu|Prijeko i informacije|preporučuje vozač|otključati lokalno šifrirane|a ne ograničavaju ove Uvjete|sporazumne radnje|samopokrenuta AI vrata|Višeplošni", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Absurd/inverted AI mistranslation or Slovenian leak in Croatian copy")
        ],
        ["th-TH"] =
        [
            (new Regex(@"ภายใต้กระโปรง|ใช้งานableได้|\bkasar\b|\btersebut\b|\bthereof\b|Independent สภาพแวดล้อม", RegexOptions.Compiled),
                "Inappropriate, foreign-leaked, or half-English AI mistranslation in Thai copy")
        ],
        ["hi-IN"] =
        [
            (new Regex(@"लागू कर सहित|लागू करों सहित|लागू करीदा|गैर-व्यापारिक लिखित लाइसेंस|अप्राकृतिक टिकट|आप्रहक|चरचा प्रदर्शन|बौद्धिक संपदा और पेटेन्ट|उचित उपयोग के खिलाफ दुरुपयोग", RegexOptions.Compiled),
                "Incorrect legal claim or gibberish mistranslation in Hindi copy")
        ],
        ["uk-UA"] =
        [
            (new Regex(@"Прес-кит|облої стіни|обойми залишаються|та Обои|придбуваєте|офлайн-паунків|знінки екрана|реквізитних та бухгалтерських|покарані збитки", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslation, gibberish, or Russian leak in Ukrainian copy")
        ],
        ["nl-NL"] =
        [
            (new Regex(@"Eenvoudige aankoop|Terugbeleid|KvK-nummer|Vind je de preview\?|gegevensonderwerpers|Inheemse AnduinOS|moedermodel|activeringskorting|ingediagnosticeerde|entsleutelen|aggregaat aansprakelijkheid|vorderingen aan te stellen", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Mistranslation, gibberish, or factual error in Dutch copy")
        ],
        ["ru-RU"] =
        [
            (new Regex(@"Отображение коммерческих прав|любую шифровку диска|отмена возврата средств|Неполученные квоты|AI-ассистированной триажей", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Severe mistranslation in Russian copy")
        ],
        ["ko-KR"] =
        [
            (new Regex(@"세금이 포함", RegexOptions.Compiled),
                "Incorrectly states taxes are included instead of calculated separately at checkout"),
            (new Regex(@"켜거나 끌고", RegexOptions.Compiled),
                "Broken grammar '켜거나 끌고' instead of '켜거나 끄고'"),
            (new Regex(@"환급 또는 바인딩|추가 벽지", RegexOptions.Compiled),
                "Mistranslated 'redeemed' as refund or 'wallpaper' as physical wall paper")
        ],
        ["ja-JP"] =
        [
            (new Regex(@"無修正", RegexOptions.Compiled),
                "Inappropriate translation '無修正' instead of '未改変' for 'unmodified'"),
            (new Regex(@"適用税を含む", RegexOptions.Compiled),
                "Incorrectly states taxes are included instead of excluded/calculated separately"),
            (new Regex(@"\bboyunca\b|パings|電話ホーム", RegexOptions.Compiled),
                "Turkish leak, corrupted token, or literal 'phone-home' calque in Japanese copy")
        ],
        ["tr-TR"] =
        [
            (new Regex(@"dosların|etkinleştirme daemonsu|Hari Tutulanlar|AB/İngiltere KVKK|Kişisel verilerimizi|ilk maddi yanıt", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Garbled typo, gibberish, inverted pronoun, or wrong legal term in Turkish"),
            (new Regex(@"uygulanabilir vergiler dahil", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Incorrectly states taxes are included instead of plus applicable taxes")
        ],
        ["da-DK"] =
        [
            (new Regex(@"virtuelt hukommelse|dit hukommelse|SHA-256-fordøjelserne|tekstfaldbag|redningslederbånd|LUKS2-opspærring|adgangsløg|betriebssystemsoftwaren|Dit modems modelnavn|upåagtet deling|fejlafgrave", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Grammatical gender error, German leak, or absurd AI mistranslation in Danish")
        ],
        ["sv-SE"] =
        [
            (new Regex(@"Virtuellt minneskontroll|All systeminställningar|Svårt att komma överens med alla dotfiles|länked till litar|förbehåller oss uttryckligen alla garantier|ISO-flaskningsverktyg|dataåsättning|repoinatorier|timely säkerhetsuppdateringar|Juridiskt grundlag|programvarulagrar|periodisk periodisk", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Grammatical error, English leak, or inverted AI mistranslation in Swedish")
        ]
    };

    [TestMethod]
    public void AllResxFilesAreValidAndHaveNoDuplicateOrEmptyEntries()
    {
        var resourcesRoot = GetResourcesRoot();
        var files = Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories).ToList();
        Assert.IsTrue(files.Count > 1000, $"Expected > 1000 .resx files, found {files.Count}.");

        var errors = new List<string>();
        foreach (var path in files)
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            XDocument doc;
            try
            {
                doc = XDocument.Load(path);
            }
            catch (Exception ex)
            {
                errors.Add($"{rel}: invalid XML ({ex.Message})");
                continue;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                if (!seen.Add(key))
                {
                    errors.Add($"{rel}: duplicate key '{Truncate(key)}'");
                }

                if (!string.IsNullOrWhiteSpace(key) && string.IsNullOrWhiteSpace(value))
                {
                    errors.Add($"{rel}: empty value for key '{Truncate(key)}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Resx structural errors:\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void AllResxFilesPreserveFormatPlaceholdersAndInlineHtmlTags()
    {
        var resourcesRoot = GetResourcesRoot();
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            var doc = XDocument.Load(path);

            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                var keyPlaceholders = PlaceholderRegex.Matches(key).Select(m => m.Value).Order().ToList();
                var valuePlaceholders = PlaceholderRegex.Matches(value).Select(m => m.Value).Order().ToList();
                if (!keyPlaceholders.SequenceEqual(valuePlaceholders))
                {
                    errors.Add($"{rel}: placeholder mismatch for '{Truncate(key)}' (expected [{string.Join(',', keyPlaceholders)}], got [{string.Join(',', valuePlaceholders)}])");
                }

                foreach (var tag in CheckedHtmlTags)
                {
                    var keyCount = CountOccurrences(key, tag);
                    var valueCount = CountOccurrences(value, tag);
                    if (keyCount != valueCount)
                    {
                        errors.Add($"{rel}: HTML tag '{tag}' count mismatch for '{Truncate(key)}' (expected {keyCount}, got {valueCount})");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Placeholder/HTML parity errors:\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void CorePublicViewsCoverAllSupportedCultures()
    {
        var projectRoot = GetProjectRoot();
        var viewsRoot = Path.Combine(projectRoot, "src", "Aiursoft.AnduinOSHome", "Views", "Home");
        var resRoot = Path.Combine(GetResourcesRoot(), "Views", "Home");
        var errors = new List<string>();

        foreach (var view in CorePublicViews)
        {
            var cshtmlPath = Path.Combine(viewsRoot, $"{view}.cshtml");
            var cshtml = File.ReadAllText(cshtmlPath);
            var activeKeys = RazorLocalizerKeyRegex.Matches(cshtml)
                .Select(m => Regex.Unescape(m.Groups[1].Value))
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            Assert.IsTrue(activeKeys.Count > 20, $"Expected > 20 active localizer keys in {view}.cshtml, found {activeKeys.Count}.");

            foreach (var culture in SupportedCultures)
            {
                var resxPath = Path.Combine(resRoot, $"{view}.{culture}.resx");
                if (!File.Exists(resxPath))
                {
                    errors.Add($"Missing resource file: Views/Home/{view}.{culture}.resx");
                    continue;
                }

                var doc = XDocument.Load(resxPath);
                var existingKeys = doc.Descendants("data")
                    .Select(d => d.Attribute("name")?.Value ?? string.Empty)
                    .ToHashSet(StringComparer.Ordinal);

                var missing = activeKeys.Where(k => !existingKeys.Contains(k)).ToList();
                if (missing.Count > 0)
                {
                    errors.Add($"Views/Home/{view}.{culture}.resx missing {missing.Count} active key(s), e.g. '{Truncate(missing[0])}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Core view localization coverage errors:\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void AllResxFilesHaveZeroCrossScriptLeaks()
    {
        var resourcesRoot = GetResourcesRoot();
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            var stem = Path.GetFileNameWithoutExtension(path);
            var dot = stem.LastIndexOf('.');
            if (dot < 0)
            {
                continue;
            }

            var culture = stem[(dot + 1)..];
            var doc = XDocument.Load(path);

            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                if (IsLanguageNameLiteral(key, value))
                {
                    continue;
                }

                if (!culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase) && KanaRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Japanese kana leak in '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if (!culture.Equals("ko-KR", StringComparison.OrdinalIgnoreCase) && HangulRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Korean Hangul leak in '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if (!IsCjkCulture(culture) && CjkRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: CJK character leak in '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if (!IsCyrillicCulture(culture) && CyrillicRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Cyrillic character leak in '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if (!IsArabicScriptCulture(culture) && ArabicRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Arabic script leak in '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if (culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase) && SimplifiedOnlyForJaRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Simplified Chinese character leak in ja-JP '{Truncate(key)}' => '{Truncate(value)}'");
                }

                if ((culture.Equals("zh-TW", StringComparison.OrdinalIgnoreCase) || culture.Equals("zh-HK", StringComparison.OrdinalIgnoreCase))
                    && SimplifiedOnlyForTcRegex.IsMatch(value))
                {
                    errors.Add($"{rel}: Simplified Chinese character leak in {culture} '{Truncate(key)}' => '{Truncate(value)}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Cross-script LLM leak errors ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void AllResxFilesHaveZeroKnownMistranslationsOrColloquialCantonese()
    {
        var resourcesRoot = GetResourcesRoot();
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            var stem = Path.GetFileNameWithoutExtension(path);
            var dot = stem.LastIndexOf('.');
            if (dot < 0)
            {
                continue;
            }

            var culture = stem[(dot + 1)..];
            if (!ForbiddenPatternsByCulture.TryGetValue(culture, out var rules))
            {
                continue;
            }

            var doc = XDocument.Load(path);
            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                foreach (var (pattern, reason) in rules)
                {
                    if (pattern.IsMatch(value))
                    {
                        errors.Add($"{rel}: {reason} in '{Truncate(key)}' => '{Truncate(value)}'");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Forbidden mistranslation regressions ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void InlineFragmentGuardrailsPreventDuplicateNumbersAndGluedSentences()
    {
        var homeRes = Path.Combine(GetResourcesRoot(), "Views", "Home");
        var errors = new List<string>();

        foreach (var culture in SupportedCultures)
        {
            var proPath = Path.Combine(homeRes, $"Pro.{culture}.resx");
            var proDoc = XDocument.Load(proPath);
            var yearVal = proDoc.Descendants("data")
                .FirstOrDefault(d => d.Attribute("name")?.Value == "year of official support")
                ?.Element("value")?.Value ?? string.Empty;
            if (yearVal.Contains('1') || yearVal.Contains('一'))
            {
                errors.Add($"Pro.{culture}.resx: 'year of official support' duplicates leading '1' (already rendered by <strong>1</strong>): '{yearVal}'");
            }

            var thankYouPath = Path.Combine(homeRes, $"ThankYou.{culture}.resx");
            var thankYouDoc = XDocument.Load(thankYouPath);
            var matchVal = thankYouDoc.Descendants("data")
                .FirstOrDefault(d => d.Attribute("name")?.Value == ". If they match, your ISO is valid.")
                ?.Element("value")?.Value ?? string.Empty;
            if (!string.IsNullOrEmpty(matchVal))
            {
                var first = matchVal[0];
                var hasCleanBoundary = first is '.' or ' ' or '。' or '।' or 'と' or '과' or '와';
                if (!hasCleanBoundary)
                {
                    errors.Add($"ThankYou.{culture}.resx: '. If they match, your ISO is valid.' glues directly onto preceding <a> link without punctuation/space: '{matchVal}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Inline fragment regressions ({errors.Count}):\n{string.Join('\n', errors)}");
    }

    [TestMethod]
    public void AllResxFilesHaveZeroLlmRepetitionLoopsOrRunawayBloat()
    {
        var resourcesRoot = GetResourcesRoot();
        var loopRegex = new Regex(@"(.{4,}?)\1{3,}", RegexOptions.Compiled | RegexOptions.Singleline);
        var punctOnlyRegex = new Regex(@"^[\.\-_=*•·\s]+$", RegexOptions.Compiled);
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            var doc = XDocument.Load(path);

            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                var match = loopRegex.Match(value);
                if (match.Success && !key.Contains(match.Value, StringComparison.Ordinal) && !punctOnlyRegex.IsMatch(match.Groups[1].Value))
                {
                    errors.Add($"{rel}: LLM repetition loop detected in '{Truncate(key)}' => '{Truncate(match.Value)}'");
                }

                if (key.Length >= 30 && value.Length > key.Length * 3.5)
                {
                    errors.Add($"{rel}: runaway bloat ({value.Length} chars vs {key.Length} English chars) in '{Truncate(key)}'");
                }

                if (!key.Contains('`') && value.Contains('`'))
                {
                    errors.Add($"{rel}: stray markdown backtick leaked into HTML text in '{Truncate(key)}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"LLM meltdown / bloat regressions ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void AllResxFilesPreserveCriticalUrlsEmailsAndIdentifiers()
    {
        var resourcesRoot = GetResourcesRoot();
        string[] criticalTokens =
        [
            "leadership@aiursoft.com",
            "support@aiursoft.com",
            "privacy@aiursoft.com",
            "legal@aiursoft.com",
            "security@aiursoft.com",
            "abuse@aiursoft.com",
            "licenses.anduinos.com",
            "cf.anduinos.com",
            "packages.anduinos.com",
            "79541265",
            "123456",
            "AOS_RECOVERY",
            "SHA256SUMS.sig",
            "anduinos_verify_recovery",
            "11111-11111-11111-11111"
        ];

        var errors = new List<string>();
        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path);
            var doc = XDocument.Load(path);

            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                foreach (var token in criticalTokens)
                {
                    if (key.Contains(token, StringComparison.Ordinal) && !value.Contains(token, StringComparison.Ordinal))
                    {
                        errors.Add($"{rel}: dropped/corrupted critical token '{token}' in '{Truncate(key)}'");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Critical identifier regressions ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void CommercialPagesPreserveCriticalPricingAndQuotaNumbers()
    {
        var homeRes = Path.Combine(GetResourcesRoot(), "Views", "Home");
        string[] commercialViews = ["Pro", "Terms", "Refund", "ThankYou", "Privacy"];
        string[] criticalNumbers = ["29", "40", "256", "2031"];
        var errors = new List<string>();

        foreach (var view in commercialViews)
        {
            foreach (var culture in SupportedCultures)
            {
                var path = Path.Combine(homeRes, $"{view}.{culture}.resx");
                if (!File.Exists(path))
                {
                    continue;
                }

                var doc = XDocument.Load(path);
                foreach (var data in doc.Descendants("data"))
                {
                    var key = data.Attribute("name")?.Value ?? string.Empty;
                    var value = NormalizeLocalizedDigits(data.Element("value")?.Value ?? string.Empty);

                    foreach (var num in criticalNumbers)
                    {
                        var numRegex = new Regex($@"(?<!\d){num}(?!\d)");
                        if (numRegex.IsMatch(key) && !numRegex.IsMatch(value))
                        {
                            errors.Add($"Views/Home/{view}.{culture}.resx: dropped critical number '{num}' in '{Truncate(key)}'");
                        }
                    }

                    if (key.Contains("4 Urgent", StringComparison.Ordinal) && !value.Contains('4'))
                    {
                        errors.Add($"Views/Home/{view}.{culture}.resx: dropped '4' Urgent quota in '{Truncate(key)}'");
                    }

                    if (key.Contains("25 Standard", StringComparison.Ordinal) && !value.Contains("25", StringComparison.Ordinal))
                    {
                        errors.Add($"Views/Home/{view}.{culture}.resx: dropped '25' Standard quota in '{Truncate(key)}'");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Commercial numeric fidelity regressions ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void LegalRegisteredAddressAndUnlocalizedFragmentsAreClean()
    {
        var resourcesRoot = GetResourcesRoot();
        var errors = new List<string>();
        string[] hallucinatedAddresses = ["金钟道", "金鐘道", "金乐道", "高士道", "高信大廈", "坚拿道", "京士柏道", "添馬艦大廈", "華昌大廈", "堅尼地道"];

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path).Replace('\\', '/');
            var cultureMatch = Regex.Match(rel, @"\.([a-z]{2}-[A-Z]{2})\.resx$");
            if (!cultureMatch.Success)
            {
                continue;
            }

            var culture = cultureMatch.Groups[1].Value;
            var doc = XDocument.Load(path);
            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;

                if (key.Contains("79541265", StringComparison.Ordinal) && key.Contains("Glenealy", StringComparison.Ordinal))
                {
                    if (!value.Contains("Glenealy", StringComparison.Ordinal) || !value.Contains("79541265", StringComparison.Ordinal))
                    {
                        errors.Add($"{rel}: legal address dropped canonical 'Glenealy' or '79541265'");
                    }

                    foreach (var badAddr in hallucinatedAddresses)
                    {
                        if (value.Contains(badAddr, StringComparison.Ordinal))
                        {
                            errors.Add($"{rel}: hallucinated HK address '{badAddr}'");
                        }
                    }
                }

                if (!culture.StartsWith("en-", StringComparison.OrdinalIgnoreCase) && value.Contains("—including", StringComparison.Ordinal))
                {
                    errors.Add($"{rel}: unlocalized '—including' in '{Truncate(value)}'");
                }

                if (value.Contains("... kapsam", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"{rel}: unfinished placeholder '... kapsam' in '{Truncate(value)}'");
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Legal address / unlocalized fragment regressions ({errors.Count}):\n{string.Join('\n', errors.Take(30))}");
    }

    [TestMethod]
    public void BritishEnglishResourcesHaveNoForeignLanguageLeaks()
    {
        var resourcesRoot = GetResourcesRoot();
        var asciiWordRegex = new Regex(@"[a-z]{3,}", RegexOptions.Compiled);
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.en-GB.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path).Replace('\\', '/');
            var doc = XDocument.Load(path);
            foreach (var data in doc.Descendants("data"))
            {
                var key = data.Attribute("name")?.Value ?? string.Empty;
                var value = data.Element("value")?.Value ?? string.Empty;
                if (string.Equals(key, value, StringComparison.Ordinal))
                {
                    continue;
                }

                var keyWords = asciiWordRegex.Matches(key.ToLowerInvariant()).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
                var valWords = asciiWordRegex.Matches(value.ToLowerInvariant()).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
                if (keyWords.Count >= 6 && valWords.Count >= 6)
                {
                    var intersection = keyWords.Count(w => valWords.Contains(w));
                    var union = keyWords.Count + valWords.Count - intersection;
                    var jaccard = union > 0 ? (double)intersection / union : 1.0;
                    if (jaccard < 0.25)
                    {
                        errors.Add($"{rel} (Jaccard {jaccard:F2}): foreign-language leak suspected in '{Truncate(key)}' => '{Truncate(value)}'");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"en-GB foreign-language leaks ({errors.Count}):\n{string.Join('\n', errors.Take(20))}");
    }

    [TestMethod]
    public void AllResxFilesHaveZeroIntraWordMixedScriptTokens()
    {
        var resourcesRoot = GetResourcesRoot();
        var tokenRegex = new Regex(@"[^\W\d_]+", RegexOptions.Compiled);
        var latinRegex = new Regex(@"[A-Za-z\u00C0-\u024F\u1E00-\u1EFF]", RegexOptions.Compiled);
        var greekRegex = new Regex(@"[\u0370-\u03ff\u1f00-\u1fff]", RegexOptions.Compiled);
        var errors = new List<string>();

        foreach (var path in Directory.EnumerateFiles(resourcesRoot, "*.resx", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(resourcesRoot, path).Replace('\\', '/');
            var doc = XDocument.Load(path);
            foreach (var data in doc.Descendants("data"))
            {
                var value = (data.Element("value")?.Value ?? string.Empty).Replace("\\n", " ");
                foreach (Match match in tokenRegex.Matches(value))
                {
                    var word = match.Value;
                    var hasLatin = latinRegex.IsMatch(word);
                    var hasGreek = greekRegex.IsMatch(word);
                    var hasCyrillic = CyrillicRegex.IsMatch(word);
                    if ((hasGreek && hasLatin) || (hasCyrillic && hasLatin) || (hasGreek && hasCyrillic))
                    {
                        errors.Add($"{rel}: mixed-script token '{word}' in '{Truncate(value)}'");
                    }
                }
            }
        }

        Assert.AreEqual(0, errors.Count, $"Intra-word mixed-script leaks ({errors.Count}):\n{string.Join('\n', errors.Take(25))}");
    }

    private static string NormalizeLocalizedDigits(string input)
    {
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var c = chars[i];
            if (c is >= '\u0660' and <= '\u0669')
            {
                chars[i] = (char)('0' + (c - '\u0660'));
            }
            else if (c is >= '\u06F0' and <= '\u06F9')
            {
                chars[i] = (char)('0' + (c - '\u06F0'));
            }
            else if (c is >= '\u0966' and <= '\u096F')
            {
                chars[i] = (char)('0' + (c - '\u0966'));
            }
        }

        return new string(chars);
    }

    private static bool IsLanguageNameLiteral(string key, string value)
    {
        return key is "English" or "Chinese" or "Japanese" or "Korean" or "Russian" or "Arabic" ||
               value.Contains("中文", StringComparison.Ordinal) ||
               value.Contains("日本語", StringComparison.Ordinal) ||
               value.Contains("Русский", StringComparison.Ordinal) ||
               value.Contains("Українська", StringComparison.Ordinal) ||
               value.Contains("العربية", StringComparison.Ordinal);
    }

    private static bool IsCjkCulture(string culture) =>
        culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("zh-TW", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("zh-HK", StringComparison.OrdinalIgnoreCase);

    private static bool IsCyrillicCulture(string culture) =>
        culture.Equals("ru-RU", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("uk-UA", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("bg-BG", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("sr-RS", StringComparison.OrdinalIgnoreCase);

    private static bool IsArabicScriptCulture(string culture) =>
        culture.Equals("ar-SA", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("fa-IR", StringComparison.OrdinalIgnoreCase) ||
        culture.Equals("ur-PK", StringComparison.OrdinalIgnoreCase);

    private static int CountOccurrences(string text, string sub)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(sub, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += sub.Length;
        }

        return count;
    }

    private static string Truncate(string text) =>
        text.Length <= 70 ? text : text[..70] + "...";

    private static string GetResourcesRoot() =>
        Path.Combine(GetProjectRoot(), "src", "Aiursoft.AnduinOSHome", "Resources");

    private static string GetProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "src", "Aiursoft.AnduinOSHome")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Project root not found.");
    }
}
