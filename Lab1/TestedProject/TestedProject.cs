using TestLibrary;

namespace TestedProject
{
    [TestClass]
    [SharedContext(typeof(TestContext))]
    public class TestedProject
    {
        private Project.Project? _project;
        private TestContext? _ctx;

        [BeforeAll]
        public void Init() 
        { 
            _project = new Project.Project();
        }

        [AfterAll]
        public void Dispose()
        {
            _project = null;
        }

        [Test]
        [TestCase(new[] { 2, 7, 11, 15 }, 9, new[] { 0, 2 })]
        [TestCase(new[] { 3, 2, 4 }, 6, new[] { 1, 2 })]
        [TestCase(new[] { 3, 3 }, 6, new[] { 0, 1 })]
        [TestCase(new[] { 1, 1}, 3, new int[] {})]
        public void TestTwoSum(int[] nums, int target, int[] expected)
        {
            Assert.AreEqualLists(expected, _project!.TwoSum(nums, target));

            _ctx!.Printer.WriteLine("TwoSum tested");
        }

        [Test]
        public void TestIsPalindrome121()
        {
            Assert.IsTrue(_project!.IsPalindrome121());

            _ctx!.Printer.WriteLine("IsPalindrome121 tested");
        }

        [Test(priority: 57)]
        [TestCase("XVIII", 18)]
        [TestCase("VII", 6)]
        public void TestRomanToInt(string s, int expected)
        {
            Assert.AreEqual(expected, _project!.RomanToInt(s));

            _ctx!.Printer.WriteLine("RomanToInt tested");
        }

        [Test]
        [TestCase("araq")]
        public async Task TestIsPalindromeAsync(string s)
        {
            var result = await _project!.IsPalindromeAsync(s);
            Assert.IsInstanceOf<bool>(result);

            _ctx!.Printer.WriteLine("IsPalindromeAsync tested");
        }

        [Test]
        [TestCase(new object?[] { "h" })]
        public async Task TestForNullIsPalindromeAsync(string? s)
        {
            var result = await _project!.IsPalindromeAsync(s);
            Assert.IsNull(result);

            _ctx!.Printer.WriteLine("IsPalindromeAsync tested");
        }
    }
}
