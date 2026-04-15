using System.ComponentModel.DataAnnotations;

namespace gestion_rh.Models;

public class Role
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
