using Project;
using TestLibrary;

namespace TestedProject
{
    [TestClass]
    public class TestedCourseService
    {
        private CourseService _courseService;

        [BeforeEach]
        public void Init()
        {
            _courseService = new CourseService();
        }

        [AfterEach]
        public void Dispose()
        {
            _courseService.Dispose();
        }

        [Test(enabled: false)]
        public void HasCourses_AfterAddingCourse_ReturnsTrue()
        {
            var newCourse = new Course { Id = 10, Title = "Unit Testing", Price = 100 };
            _courseService.AddCourse(newCourse);

            Assert.IsTrue(_courseService.HasCourses());
        }

        [Test(priority: 4)]
        [TestCase(1, "C# Basics")]
        [TestCase(2, "Flutter Advance")]
        public void GetCourseById_ExistingId_ReturnsCorrectCourse(int id, string title)
        {
            var newCourse = new Course { Id = id, Title = title, Price = 50, DurationHours = 20 };
            _courseService.AddCourse(newCourse);

            var result = _courseService.GetCourseById(id);
            Assert.AreEqual(title, result.Title);
        }

        [Test]
        public void GetCourseById_NonExistentId_ReturnsNull()
        {
            var course = _courseService.GetCourseById(999);
            Assert.IsNull(course);
        }

        [Test(priority: 5)]
        public void GetCourseById_ValidId_ReturnsCourseInstance()
        {
            var newCourse = new Course { Id = 5, Title = "English", Price = 10 };
            _courseService.AddCourse(newCourse);

            var course = _courseService.GetCourseById(5);
            Assert.IsInstanceOf<Course>(course);
        }

        [Test]
        public void AddCourse_EmptyTitle_ThrowsArgumentException()
        {
            var invalidCourse = new Course { Title = "" };
            Assert.Throws<ArgumentException>(() => _courseService.AddCourse(invalidCourse));
        }
    }
}
