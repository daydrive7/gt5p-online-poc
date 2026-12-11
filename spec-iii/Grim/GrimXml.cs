using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Gt5pOnlineServer.Grim;

// Port of grim_http.py GrimServer.grim_envelope / parse_grim_envelope / xml_decline / xml_maintenance.
public static class GrimXml
{
    public static string SpecIiiServerList(Uri http, GrimSection grim, bool weatherEnabled, XElement? servers = null)
    {
        XElement Option(string key, string value) =>
            new("option", new XAttribute("key", key), new XAttribute("value", value));

        servers ??= new XElement("servers",
            new XElement("server",
                new XElement("name", "gt5p"),
                Option("online.gttv.enable", "0"),
                Option("online.gtnews.enable", "1"),
                Option("online.onlinearcade.enable", "1"),
                Option("online.timetrial.enable", "1")));

        var features = servers.Elements("server").FirstOrDefault(server => (string?)server.Element("name") == "gt5p");
        if (features is not null)
        {
            void SetDefault(string key, string value)
            {
                if (!features.Elements("option").Any(option => (string?)option.Attribute("key") == key))
                    features.Add(Option(key, value));
            }

            SetDefault("online.mypage.calendar", "1");
            SetDefault("online.weather", weatherEnabled ? "1" : "0");
            SetDefault("online.weather.expiresec", "7200");
        }

        servers.Add(new XElement("server",
            new XElement("name", "grim_http"),
            new XElement("host", http.Host),
            new XElement("port", http.Port),
            new XElement("url", http.GetLeftPart(UriPartial.Authority)),
            Option("online.extendsession.interval", "600"),
            Option("maintenance", grim.Maintenance ? "1" : "0"),
            Option("maintenance.message", grim.MaintenanceMessage)));

        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + servers + "\n";
    }

    public static string Envelope(string result = "1", IDictionary<string, string>? fields = null)
    {
        var root = new XElement("grim", new XElement("result", result));
        if (fields != null)
            foreach (var (k, v) in fields)
            {
                // Native matching start-element callback 0x79bd30 builds the
                // driver vector from user attributes (not user_id text nodes).
                if (k == "users")
                    foreach (var user in JsonSerializer.Deserialize<MatchingUser[]>(v) ?? [])
                        root.Add(new XElement("user",
                            new XAttribute("user_id", user.OnlineId),
                            new XAttribute("user_no", user.UserNumber),
                            new XAttribute("sce_np_id", user.PeerId),
                            user.GridOrder is { } grid ? new XAttribute("grid_order", grid) : null,
                            user.EligibleMigration is { } migration ? new XAttribute("eligible_migration", migration) : null));
                else
                    root.Add(new XElement(k, v));
            }
        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + root + "\n";
    }

    public static (string Command, Dictionary<string, string> Params) ParseEnvelope(byte[] body)
    {
        try
        {
            using var stream = new MemoryStream(body, writable: false);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            var root = XElement.Load(reader, LoadOptions.PreserveWhitespace);
            if (root.Name != "grim" || root.Elements("command").Count() != 1 || root.Elements("params").Count() > 1)
                return ("", new());
            var cmd = root.Element("command")?.Value.Trim() ?? "";
            var ps = new Dictionary<string, string>();
            var paramsEl = root.Element("params");
            if (paramsEl != null)
                foreach (var p in paramsEl.Elements())
                {
                    var key = p.Attribute("key")?.Value;
                    if (p.Name != "param" || string.IsNullOrWhiteSpace(key) || !ps.TryAdd(key, p.Value))
                        return ("", new());
                }
            return (cmd, ps);
        }
        catch
        {
            return ("", new());
        }
    }

    public static string Decline(string msg)
        => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
         + $"<grim><result>0</result><message>{Escape(msg)}</message></grim>\n";

    public static string Maintenance(string msg)
        => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
         + $"<grim><result>0</result><maintenance>1</maintenance><message>{Escape(msg)}</message></grim>\n";

    public static string TicketResult(string nickname, string userId, long userNumber, string serverTime)
        => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
         + "<TicketResult>\n"
         + "  <result>1</result>\n"
         + $"  <Nickname>{Escape(nickname)}</Nickname>\n"
         + $"  <UserId>{Escape(userId)}</UserId>\n"
         + $"  <UserNumber>{userNumber}</UserNumber>\n"
         // Native ticket parser 0x793e18 uses lowercase identity fields.
         + $"  <user_id>{Escape(userId)}</user_id>\n"
         + $"  <user_no>{userNumber}</user_no>\n"
         + $"  <ServerTime>{Escape(serverTime)}</ServerTime>\n"
         + "</TicketResult>\n";

    private static string Escape(string s)
        => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
