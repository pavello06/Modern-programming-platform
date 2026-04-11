using MUnit;
using Project;

namespace Test
{
    [TestClass]
    public class AdvancedFeaturesTesting
    {
        public IEnumerable<object?[]> GenerateCourseData()
        {
            yield return ["Machine Learning", "ML Basics", 150.0];
            yield return ["Web Development", "HTML/CSS/JS", 80.5];
            yield return ["Database Design", "SQL and NoSQL", 120.0];
        }

        [Test(true, 1)]
        [TestCaseSource(nameof(GenerateCourseData))]
        [TestCategory("Advanced")]
        public void DynamicTest_WithYieldIterator(string title, string desc, double price)
        {
            Thread.Sleep(100);
            var course = new Project.Course(null, title, desc, 40, price);

            Assert.IsNotNull(course.Title);
            Assert.IsTrue(course.Price > 0);
        }

        [Test(true, 2)]
        [TestCategory("Integration")]
        public void StandardIntegrationTest()
        {
            Thread.Sleep(50);
            Assert.IsTrue(true);
        }

        [Test(true, 3)]
        [TestCategory("SkipMe")]
        public void IgnoredByFilterTest()
        {
            Assert.Fail("Этот тест не должен был запуститься из-за фильтрации!");
        }
    }

    [TestClass]
    public class CourseTesting
    {
        private CourseRepository? _courseRepository;

        [BeforeAll]
        public void Init()
        {
            _courseRepository = new CourseRepository();
        }

        [AfterAll]
        public void Dispose()
        {
            _courseRepository = null;
        }

        [Test(true, 1, 400)]
        public void FindAll_InitialState_ReturnsEmptyList()
        {
            Thread.Sleep(500);
            Assert.AreArraysEqual([], _courseRepository!.FindAll());
        }

        [Test(true, 2)]
        public void Save_NewCourse_ReturnsCourseWithId()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "Mathematics", Description = "Math course" };

            var saved = _courseRepository!.Save(course);

            Assert.IsNotNull(saved.Id);

            var found = _courseRepository.FindById(saved.Id ?? 0);
            Assert.IsNotNull(found);
            Assert.AreEqual("Mathematics", found!.Title);
        }

        [Test(true, 2)]
        public void Save_DuplicateTitle_ThrowsAlreadyExistException()
        {
            Thread.Sleep(500);
            var course1 = new Course { Title = "Physics", Description = "Physics course" };
            var course2 = new Course { Title = "Physics", Description = "Another physics course" };

            _courseRepository!.Save(course1);

            var ex = Assert.Throws<AlreadyExistException>(() => _courseRepository.Save(course2));

            Assert.IsInstanceOf<AlreadyExistException>(ex);
        }

        [Test(true, 3)]
        public void FindById_ExistingId_ReturnsCourse()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "Chemistry", Description = "Chemistry course" };
            var saved = _courseRepository!.Save(course);

            var found = _courseRepository.FindById(saved.Id ?? 0);

            Assert.IsNotNull(found);
            Assert.AreEqual("Chemistry", found!.Title);
            Assert.AreEqual(saved.Id, found.Id);
        }

        [Test(true, 3)]
        public void FindById_NonExistingId_ReturnsNull()
        {
            Thread.Sleep(500);
            var result = _courseRepository!.FindById(999);

            Assert.IsNull(result);
        }

        [Test(true, 3)]
        public void ExistsById_ExistingId_ReturnsTrue()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "Biology", Description = "Biology course" };
            var saved = _courseRepository!.Save(course);

            var exists = _courseRepository.ExistsById(saved.Id ?? 0);

            Assert.IsTrue(exists);
        }

        [Test(true, 3)]
        public void ExistsById_NonExistingId_ReturnsFalse()
        {
            Thread.Sleep(500);
            var exists = _courseRepository!.ExistsById(999);

            Assert.IsFalse(exists);
        }

        [Test(true, 4)]
        public void DeleteById_ExistingId_RemovesCourse()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "History", Description = "History course" };
            var saved = _courseRepository!.Save(course);
            var id = saved.Id ?? 0;

            Assert.IsTrue(_courseRepository.ExistsById(id));

            _courseRepository.DeleteById(id);

            Assert.IsFalse(_courseRepository.ExistsById(id));
            Assert.IsNull(_courseRepository.FindById(id));
        }

        [Test(true, 4)]
        public void DeleteById_NonExistingId_ThrowsNotExistException()
        {
            Thread.Sleep(500);
            var ex = Assert.Throws<NotExistException>(() => _courseRepository!.DeleteById(999));

            Assert.IsInstanceOf<NotExistException>(ex);
        }

        [TestCase("Programming", "Programming course")]
        [TestCase("Algorithms", "Algorithms course")]
        [TestCase("Data Structures", "DS course")]
        [Test(true, 5)]
        public void Save_ParameterizedTest_ReturnsCorrectCourse(string title, string description)
        {
            Thread.Sleep(500);
            var course = new Course { Title = title, Description = description };

            var saved = _courseRepository!.Save(course);

            Assert.IsNotNull(saved.Id);
            Assert.AreEqual(title, saved.Title);
            Assert.AreEqual(description, saved.Description);

            var found = _courseRepository.FindById(saved.Id ?? 0);
            Assert.IsNotNull(found);
            Assert.AreEqual(title, found!.Title);
        }

        [Test(true, 6)]
        public void FindAll_MultipleCourses_ReturnsAllCourses()
        {
            Thread.Sleep(500);
            var tempRepo = new CourseRepository();

            var courses = new[]
            {
                new Course { Title = "Math", Description = "Math" },
                new Course { Title = "Physics", Description = "Physics" },
                new Course { Title = "Chemistry", Description = "Chemistry" }
            };

            foreach (var course in courses)
            {
                tempRepo.Save(course);
            }

            var allCourses = tempRepo.FindAll();

            Assert.AreArraysEqual(courses, allCourses);
        }

        [Test(true, 7)]
        public void Save_CourseWithoutTitle_ThrowsException()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "", Description = "No title" };

            try
            {
                _courseRepository!.Save(course);
                Assert.Fail("Expected exception for empty title");
            }
            catch (Exception ex)
            {
                Assert.IsTrue(ex is EmptyFieldException);
            }
        }

        [Test(false, 8)]
        public void DisabledTest_ShouldNotRun()
        {
            Thread.Sleep(500);
            Assert.Fail("This test should be disabled");
        }
    }

    [TestClass]
    public class CourseTestingCopy
    {
        private CourseRepository? _courseRepository;

        [BeforeAll]
        public void Init()
        {
            _courseRepository = new CourseRepository();
        }

        [AfterAll]
        public void Dispose()
        {
            _courseRepository = null;
        }

        [Test(true, 1, 300)]
        public void FindAll_InitialState_ReturnsEmptyList()
        {
            Thread.Sleep(100);
            Assert.AreArraysEqual([], _courseRepository!.FindAll());
        }

        [Test(true, 2)]
        public void Save_NewCourse_ReturnsCourseWithId()
        {
            Thread.Sleep(500);
            var course = new Course { Title = "Mathematics", Description = "Math course" };

            var saved = _courseRepository!.Save(course);

            Assert.IsNotNull(saved.Id);

            var found = _courseRepository.FindById(saved.Id ?? 0);
            Assert.IsNotNull(found);
            Assert.AreEqual("Mathematics", found!.Title);
        }

        [Test(true, 2)]
        public void Save_DuplicateTitle_ThrowsAlreadyExistException()
        {
            Thread.Sleep(500);
            var course1 = new Course { Title = "Physics", Description = "Physics course" };
            var course2 = new Course { Title = "Physics", Description = "Another physics course" };

            _courseRepository!.Save(course1);

            var ex = Assert.Throws<AlreadyExistException>(() => _courseRepository.Save(course2));

            Assert.IsInstanceOf<AlreadyExistException>(ex);
        }

        [Test(true, 3)]
        public void FindById_ExistingId_ReturnsCourse()
        {
            var course = new Course { Title = "Chemistry", Description = "Chemistry course" };
            var saved = _courseRepository!.Save(course);

            var found = _courseRepository.FindById(saved.Id ?? 0);

            Assert.IsNotNull(found);
            Assert.AreEqual("Chemistry", found!.Title);
            Assert.AreEqual(saved.Id, found.Id);
        }

        [Test(true, 3)]
        public void FindById_NonExistingId_ReturnsNull()
        {
            var result = _courseRepository!.FindById(999);

            Assert.IsNull(result);
        }

        [Test(true, 3)]
        public void ExistsById_ExistingId_ReturnsTrue()
        {
            var course = new Course { Title = "Biology", Description = "Biology course" };
            var saved = _courseRepository!.Save(course);

            var exists = _courseRepository.ExistsById(saved.Id ?? 0);

            Assert.IsTrue(exists);
        }

        [Test(true, 3)]
        public void ExistsById_NonExistingId_ReturnsFalse()
        {
            var exists = _courseRepository!.ExistsById(999);

            Assert.IsFalse(exists);
        }

        [Test(true, 4)]
        public void DeleteById_ExistingId_RemovesCourse()
        {
            var course = new Course { Title = "History", Description = "History course" };
            var saved = _courseRepository!.Save(course);
            var id = saved.Id ?? 0;

            Assert.IsTrue(_courseRepository.ExistsById(id));

            _courseRepository.DeleteById(id);

            Assert.IsFalse(_courseRepository.ExistsById(id));
            Assert.IsNull(_courseRepository.FindById(id));
        }

        [Test(true, 4)]
        public void DeleteById_NonExistingId_ThrowsNotExistException()
        {
            var ex = Assert.Throws<NotExistException>(() => _courseRepository!.DeleteById(999));

            Assert.IsInstanceOf<NotExistException>(ex);
        }

        [TestCase("Programming", "Programming course")]
        [TestCase("Algorithms", "Algorithms course")]
        [TestCase("Data Structures", "DS course")]
        [Test(true, 5)]
        public void Save_ParameterizedTest_ReturnsCorrectCourse(string title, string description)
        {
            var course = new Course { Title = title, Description = description };

            var saved = _courseRepository!.Save(course);

            Assert.IsNotNull(saved.Id);
            Assert.AreEqual(title, saved.Title);
            Assert.AreEqual(description, saved.Description);

            var found = _courseRepository.FindById(saved.Id ?? 0);
            Assert.IsNotNull(found);
            Assert.AreEqual(title, found!.Title);
        }

        [Test(true, 6)]
        public void FindAll_MultipleCourses_ReturnsAllCourses()
        {
            var tempRepo = new CourseRepository();

            var courses = new[]
            {
                new Course { Title = "Math", Description = "Math" },
                new Course { Title = "Physics", Description = "Physics" },
                new Course { Title = "Chemistry", Description = "Chemistry" }
            };

            foreach (var course in courses)
            {
                tempRepo.Save(course);
            }

            var allCourses = tempRepo.FindAll();

            Assert.AreArraysEqual(courses, allCourses);
        }

        [Test(true, 7)]
        public void Save_CourseWithoutTitle_ThrowsException()
        {
            var course = new Course { Title = "", Description = "No title" };

            try
            {
                _courseRepository!.Save(course);
                Assert.Fail("Expected exception for empty title");
            }
            catch (Exception ex)
            {
                Assert.IsTrue(ex is EmptyFieldException);
            }
        }

        [Test(false, 8)]
        public void DisabledTest_ShouldNotRun()
        {
            Assert.Fail("This test should be disabled");
        }
    }
}
