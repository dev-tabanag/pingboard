using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // What every admin table asks for: search, sort, filter and one page. Unknown sort keys fall back to the default.
    public class AdminListQueryModel
    {
        [MaxLength(100)]
        public string? Search { get; set; }

        // The column to sort by (each list documents its keys).
        [MaxLength(30)]
        public string? Sort { get; set; }

        // "asc" or "desc".
        [MaxLength(4)]
        public string? Dir { get; set; }

        // A list-specific filter (for example "suspended" for users).
        [MaxLength(50)]
        public string? Filter { get; set; }

        public int Limit { get; set; } = 25;

        public int Offset { get; set; }
    }
}
