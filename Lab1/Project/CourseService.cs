namespace Project
{
    public class CourseService
    {
        private readonly Database _db;

        public CourseService()
        {
            _db = new Database();
            _db.Init();
        }

        public CourseService(Database db)
        {
            _db = db;
        }

        public void Dispose()
        {
            _db.Dispose();
        }

        public void AddCourse(Course course)
        {
            //if (string.IsNullOrEmpty(course.Title))
                //throw new ArgumentException("Title cannot be empty");

            _db.Courses.Add(course);
        }

        public bool HasCourses()
        {
            return _db.Courses.Count > 0;
        }

        public Course? GetCourseById(int id)
        {
            return _db.Courses.FirstOrDefault(c => c.Id == id);
        }

        public Course[] GetFreeCourses()
        {
            return _db.Courses.Where(c => c.Price == 0).ToArray();
        }

        public List<Course> GetAllCourses()
        {
            return _db.Courses;
        }
    }
}