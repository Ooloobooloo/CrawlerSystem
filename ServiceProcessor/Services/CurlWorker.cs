using System.Text;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ServiceProcessor.Data;
using ServiceProcessor.Models;

namespace ServiceProcessor.Services;

public class CurlWorker : BackgroundService
{
    private const string QueueName = "crawler";
    private const string ErrorQueueName = "crawler_error";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CurlWorker> _logger;

    public CurlWorker(IServiceScopeFactory scopeFactory, ILogger<CurlWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory() { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        await channel.QueueDeclareAsync(queue: ErrorQueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var link = Encoding.UTF8.GetString(body);

            _logger.LogInformation("Đang xử lý URL: {Link}", link);

            try
            {
                await ProcessLinkAsync(link);
                await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Lỗi khi xử lý URL: {Link}", link);

                var errorBody = Encoding.UTF8.GetBytes(link);
                await channel.BasicPublishAsync<BasicProperties>(exchange: "", routingKey: ErrorQueueName, mandatory: false, basicProperties: null, body: errorBody);

                await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
            }
        };

        await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer);

        _logger.LogInformation("[*] Đang chờ dữ liệu từ Queue...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessLinkAsync(string link)
    {
        var web = new HtmlWeb();
        var doc = web.Load(link);

        var articleNode = doc.DocumentNode.QuerySelector("article")
                          ?? doc.DocumentNode.QuerySelector(".article-detail")
                          ?? throw new Exception("Không tìm thấy bài viết");

        var titleNode = articleNode.QuerySelector("h1") ?? throw new Exception("Không tìm tiêu đề");
        var descNode = articleNode.QuerySelector("p") ?? throw new Exception("Không tìm mô tả");

        var title = titleNode.InnerText.Trim();
        var description = descNode.InnerText.Trim();

        titleNode.Remove();
        var content = articleNode.InnerHtml;

        var article = new Article
        {
            Title = title,
            Description = description,
            Content = content,
            Url = link,
            CrawledAt = DateTime.Now
        };

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        bool exists = await context.Articles.AnyAsync(a => a.Url == article.Url);
        if (exists)
        {
            _logger.LogInformation("Bài viết đã tồn tại, bỏ qua: {Link}", link);
            return;
        }

        try
        {
            context.Articles.Add(article);
            await context.SaveChangesAsync();
            _logger.LogInformation("Đã lưu bài viết: {Title}", title);
        }
        catch (DbUpdateException)
        {
            _logger.LogWarning("Trùng URL do race condition, database đã tự chặn: {Link}", link);
        }
    }
}