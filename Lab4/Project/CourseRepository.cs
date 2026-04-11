using System.Diagnostics.Metrics;

namespace Project
{
    public class CourseRepository
    {
        private readonly Dictionary<int, Course> _courses = [];
        private int _counter = 0;

        public Course[] FindAll()
        {
            return [.. _courses.Values];
        }

        public Course? FindById(int id)
        {
            if (!_courses.ContainsKey(id))
            {
                return null;
            }
            return _courses[id];
        }

        public Course Save(Course course)
        {
            if (course.Title.Length == 0)
            {
                throw new EmptyFieldException();
            }
            if (_courses.Values.Any((c) => c.Title == course.Title)) {
                throw new AlreadyExistException();
            }
            course.Id = _counter++;
            _courses.Add(course.Id ?? 0, course);
            return course;
        }

        public bool ExistsById(int id)
        {
            return _courses.ContainsKey(id);
        }

        public void DeleteById(int id)
        {
            if (!_courses.ContainsKey(id))
            {
                throw new NotExistException();
            }
            _courses.Remove(id);
        }
    }

    public class AlreadyExistException : Exception { }
    public class NotExistException : Exception { }
    public class EmptyFieldException : Exception { }
}
