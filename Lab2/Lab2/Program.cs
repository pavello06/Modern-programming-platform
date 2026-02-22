using Test;

namespace Lab2
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Runner.Run(typeof(CourseTesting).Assembly, 1);
            Runner.Run(typeof(CourseTesting).Assembly, 2);
        }
    }
}
