namespace DotaStats.MVC.Models
{
    public class About
    {
        public required string Title { get; set; }
        public required string Description { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
    }
}

