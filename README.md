# Crawler System - VnExpress Thể thao

Hệ thống thu thập dữ liệu (Web Crawler) từ VnExpress chuyên mục Thể thao, sử dụng kiến trúc Producer-Consumer với RabbitMQ.

## Tech Stack

- **Language & Framework:** C# / .NET 8.0
- **CSS Selectors:** Fizzler.Systems.HtmlAgilityPack (thay thế XPath)
- **HTML Parsing:** HtmlAgilityPack
- **Message Queue:** RabbitMQ 7.2.1
- **Database:** MySQL + Pomelo Entity Framework Core
- **Architecture:** Producer-Consumer Pattern

## Cài đặt

### 1. MySQL (XAMPP)

- Khởi động MySQL từ XAMPP Control Panel
- Tạo database: `crawler_db` (hoặc để migration tự tạo)



cd ServiceProcessor
dotnet add package Pomelo.EntityFrameworkCore.MySql
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package HtmlAgilityPack
dotnet add package Fizzler.Systems.HtmlAgilityPack
dotnet add package RabbitMQ.Client

cd ../CrawlerProducer
dotnet add package HtmlAgilityPack
dotnet add package Fizzler.Systems.HtmlAgilityPack
dotnet add package RabbitMQ.Client






https://drive.google.com/file/d/1K4JsnJylJZzO8UbDb1ufmWpFy0Tvc0Vr/view?usp=sharing
