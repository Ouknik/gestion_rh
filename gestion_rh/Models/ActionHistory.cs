using System.ComponentModel.DataAnnotations;

namespace gestion_rh.Models;

public class ActionHistory
{
    public int Id { get; set; }

    [Display(Name = "Actor")]
    public int ActorId { get; set; }

    [Required]
    [StringLength(30)]
    public string RoleName { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string ActionType { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string EntityType { get; set; } = string.Empty;

    public int? EntityId { get; set; }

    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Employee? Actor { get; set; }
}
