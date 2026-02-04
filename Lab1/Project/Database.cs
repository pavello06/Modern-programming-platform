using TestLibrary;

namespace Project
{
    public class Database : ISharedContext
    {
        public List<Course> Courses { get; private set; }
        public bool IsConnected { get; private set; }

        public void Init()
        {
            Console.WriteLine("Connect to Database");
            Courses = new List<Course>();
            IsConnected = true;
        }

        public void Dispose()
        {
            IsConnected = false;
            Courses?.Clear();
            Console.WriteLine("Disconnect from Database");
        }
    }
}
