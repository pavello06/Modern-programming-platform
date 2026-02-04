using Project;
using TestLibrary;

namespace TestedProject
{
    [TestClass]
    [SharedContext(typeof(Database))]
    public class TestedCourseServiceWithSharedContext
    {
        private readonly CourseService _courseService;

        public TestedCourseServiceWithSharedContext(Database database)
        {
            _courseService = new CourseService(database);
        }

        [Test]
        public void ToString_FormatCheck_ReturnsTitleWithCurrency()
        {
            var course = new Course { Title = "C#", Price = 99 };

            Assert.StringContains("$99", course.ToString());
        }

        [Test]
        public void GetAllCourses_AfterAddingCourse_CollectionIsNotEmpty()
        {
            _courseService.AddCourse(new Course { Id = 10, Title = "Pro C#", Price = 50 });

            var courses = _courseService.GetAllCourses();

            Assert.IsNotEmpty(courses);
        }

        [Test]
        public void DurationHours_StandardCourse_IsWithinAllowedRange()
        {
            var course = new Course { Id = 11, Title = "QA", DurationHours = 40 };

            Assert.IsInRange(course.DurationHours, 1, 100);
        }

        [Test]
        public void GetAllCourses_Validation_AllItemsHaveNonNegativePrice()
        {
            _courseService.AddCourse(new Course { Id = 12, Title = "Unity", Price = 10 });

            var courses = _courseService.GetAllCourses();

            Assert.All(courses, c => c.Price >= 0);
        }

        [Test]
        public void GetFreeCourses_RequestFreeItems_ReturnsMatchingArray()
        {
            var freeCourse = new Course { Id = 100, Title = "Intro", Price = 0 };
            _courseService.AddCourse(freeCourse);

            var expected = new Course[] { freeCourse };
            var actual = _courseService.GetFreeCourses();

            Assert.AreArraysEqual(expected, actual);
        }
    }
}