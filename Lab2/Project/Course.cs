namespace Project
{
    public class Course(int? id = null, string title = "", string description = "", int ducationHours = 0, double price = 0.0)
    {
        public int? Id { get; set; } = id;
        public string Title { get; set; } = title;
        public string Description { get; set; } = description;
        public int DurationHours { get; set; } = ducationHours;
        public double Price { get; set; } = price;
    }
}
