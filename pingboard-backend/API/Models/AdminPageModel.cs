namespace API.Models
{
    // One page of a list, plus how many items match in total.
    public class AdminPageModel<T>
    {
        public List<T> Items { get; set; } = [];

        public int Total { get; set; }
    }
}
