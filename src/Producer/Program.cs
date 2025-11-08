using ElectroPi.Shared.Models;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

Console.WriteLine("Producer starting...");

var factory = new ConnectionFactory() { HostName = Environment.GetEnvironmentVariable("RabbitMq__Host") ?? "rabbitmq" };
using var conn = factory.CreateConnection();
using var ch = conn.CreateModel();

ch.ExchangeDeclare("analytics.raw", ExchangeType.Fanout, durable: true);
ch.QueueDeclare("analytics.raw.q", durable: true, exclusive: false, autoDelete: false, arguments: null);
ch.QueueBind("analytics.raw.q", "analytics.raw", "");

// Load local mock files (mounted in container)
var gaPath = "/data/ga.json";
var psiPath = "/data/psi.json";
if (!File.Exists(gaPath) || !File.Exists(psiPath))
{
    Console.WriteLine("Mock files not found - ensure mock_data mounted to /data in container");
    return;
}
var ga = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(gaPath))!;
var psi = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(psiPath))!;

// build a simple lookup for psi by date+page
var psiDict = psi.ToDictionary(d => d["date"].ToString() + "|" + d["page"].ToString(), d => d);

int published = 0;
foreach (var g in ga)
{
    var key = g["date"].ToString() + "|" + g["page"].ToString();
    psiDict.TryGetValue(key, out var p);
    var rec = new AnalyticsRecord
    {
        Date = g["date"].ToString() ?? string.Empty,
        Page = g["page"].ToString() ?? string.Empty,
        Users = Convert.ToInt32(g.ContainsKey("users") ? g["users"] : 0),
        Sessions = Convert.ToInt32(g.ContainsKey("sessions") ? g["sessions"] : 0),
        Views = Convert.ToInt32(g.ContainsKey("views") ? g["views"] : 0),
        PerformanceScore = p != null ? Convert.ToDouble(p["performanceScore"]) : 0.0,
        LCPms = p != null ? Convert.ToInt32(p["LCP_ms"]) : 0
    };
    var json = JsonSerializer.Serialize(rec);
    var body = Encoding.UTF8.GetBytes(json);
    ch.BasicPublish(exchange: "analytics.raw", routingKey: "", basicProperties: null, body: body);
    published++;
    Console.WriteLine($"Published: {json}");
}
Console.WriteLine($"Done. Published {published} messages.");
