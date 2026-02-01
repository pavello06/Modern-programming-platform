using System;
using System.Collections.Generic;
using System.Text;

namespace TestedProject
{
    public class TestContext
    {
        public IPrinter Printer { get; }

        public TestContext()
        {
            Printer = new FilePrinter("test_results.txt");
        }
    }

}
