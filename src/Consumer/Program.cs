using ElectroPi.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using ElectroPi.Consumer.Data;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        var conn = ctx.Configuration.GetConnectionString("DefaultConnection") 
                   ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                   ?? "Host=postgres;Database=electropi;Username=ep_user;Password=ep_pass";
        services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(conn));
        services.AddHostedService<RabbitWorker>();
    })
    .Build();

await host.RunAsync();

public class RabbitWorker : BackgroundService
{
    private readonly IServiceProvider _sp;
    public RabbitWorker(IServiceProvider sp) => _sp = sp;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _ = Task.Run(() => StartConsumer(stoppingToken), stoppingToken);
        return Task.CompletedTask;
    }

    private void StartConsumer(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory() { HostName = Environment.GetEnvironmentVariable("RabbitMq__Host") ?? "rabbitmq" };
        using var conn = factory.CreateConnection();
        using var ch = conn.CreateModel();

        ch.ExchangeDeclare("analytics.raw", ExchangeType.Fanout, durable: true);
        ch.QueueDeclare("analytics.raw.q", durable: true, exclusive: false, autoDelete: false, arguments: null);
        ch.QueueBind("analytics.raw.q", "analytics.raw", "");

        var consumer = new EventingBasicConsumer(ch);
        consumer.Received += async (s, ea) =>
        {
            var body = ea.Body.ToArray();
            var txt = Encoding.UTF8.GetString(body);
            Console.WriteLine($"[consumer] received: {txt}");
            var record = JsonSerializer.Deserialize<AnalyticsRecord>(txt);
            if (record is null) { ch.BasicAck(ea.DeliveryTag, false); return; }

            // Try save with retry
            int attempts = 0;
            bool success = false;
            while (attempts < 3 && !success)
            {
                attempts++;
                try
                {
                    using var scope = _sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    // save RawData
                    var rd = new RawData
                    {
                        Date = DateTime.Parse(record.Date),
                        Page = record.Page,
                        Users = record.Users,
                        Sessions = record.Sessions,
                        Views = record.Views,
                        PerformanceScore = record.PerformanceScore,
                        LCPms = record.LCPms,
                        ReceivedAt = DateTime.UtcNow
                    };
                    db.RawData.Add(rd);

                    // update or create DailyStat
                    var dateOnly = rd.Date.Date;
                    var ds = db.DailyStats.FirstOrDefault(x => x.Date == dateOnly);
                    if (ds == null)
                    {
                        ds = new DailyStat { Date = dateOnly, TotalUsers = rd.Users, TotalSessions = rd.Sessions, TotalViews = rd.Views, AvgPerformance = rd.PerformanceScore, LastUpdatedAt = DateTime.UtcNow };
                        db.DailyStats.Add(ds);
                    }
                    else
                    {
                        // simple aggregate update (note: not idempotent — production should dedupe)
                        ds.TotalUsers += rd.Users;
                        ds.TotalSessions += rd.Sessions;
                        ds.TotalViews += rd.Views;
                        ds.AvgPerformance = (ds.AvgPerformance + rd.PerformanceScore) / 2.0;
                        ds.LastUpdatedAt = DateTime.UtcNow;
                        db.DailyStats.Update(ds);
                    }
                    db.SaveChanges();
                    success = true;
                    ch.BasicAck(ea.DeliveryTag, false);
                    Console.WriteLine($"[consumer] saved record for {rd.Page} {rd.Date:d}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[consumer] save failed (attempt {attempts}): {ex.Message}");
                    Task.Delay(1000 * attempts).Wait();
                }
            }
            if (!success)
            {
                // Nack and requeue = false so message will be dropped (or go to DLQ if configured)
                ch.BasicNack(ea.DeliveryTag, false, false);
            }
        };

        ch.BasicConsume("analytics.raw.q", autoAck: false, consumer);
        Console.WriteLine("[consumer] listening...");
        while (!stoppingToken.IsCancellationRequested)
        {
            Task.Delay(1000, stoppingToken).Wait();
        }
    }
}
