using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;
using RabbitMQ.Client;

const string CategoryUrl = "https://vnexpress.net/the-thao";
const string QueueName = "crawler";

Console.WriteLine("[*] Bắt đầu crawl danh sách bài viết...");

var web = new HtmlWeb();
var doc = web.Load(CategoryUrl);

var linkNodes = doc.DocumentNode.QuerySelectorAll("a[href]");

if (linkNodes == null || !linkNodes.Any())
{
    Console.WriteLine("[!] Không tìm thấy link nào. Kiểm tra lại selector.");
    return;
}

var validLinks = linkNodes
    .Select(n => n.GetAttributeValue("href", string.Empty))
    .Where(href =>
        !string.IsNullOrWhiteSpace(href) &&
        href.StartsWith("https://vnexpress.net/") &&
        href.EndsWith(".html") &&
        !href.Contains("video") &&
        Regex.IsMatch(href, @"-\d+\.html$")
    )
    .Distinct()
    .ToList();

Console.WriteLine($"[*] Tìm thấy {validLinks.Count} link hợp lệ.");

await SendToQueue(validLinks);

async Task SendToQueue(List<string> links)
{
    var factory = new ConnectionFactory() { HostName = "localhost" };
    await using var connection = await factory.CreateConnectionAsync();
    using var channel = await connection.CreateChannelAsync();

    await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

    foreach (var link in links)
    {
        var body = Encoding.UTF8.GetBytes(link);

        var properties = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync<BasicProperties>(exchange: "", routingKey: QueueName, mandatory: false, basicProperties: properties, body: body);
        Console.WriteLine($" [x] Đã gửi: {link}");
    }

    Console.WriteLine("[*] Hoàn tất gửi dữ liệu vào Queue.");
}