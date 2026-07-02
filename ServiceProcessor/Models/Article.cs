using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceProcessor.Models;

public class Article
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Column(TypeName = "longtext")]
    public string? Content { get; set; }

    [Required]
    [StringLength(1000)]
    public string Url { get; set; } = string.Empty;

    public DateTime CrawledAt { get; set; } = DateTime.Now;
}