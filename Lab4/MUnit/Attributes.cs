namespace MUnit
{
    [AttributeUsage(AttributeTargets.Class)]
    public class TestClassAttribute : Attribute { }


    [AttributeUsage(AttributeTargets.Method)]
    public class TestAttribute(bool enabled = true, int priority = 0, int duration = Timeout.Infinite) : Attribute
    {
        public bool Enabled { get; } = enabled;
        public int Priority { get; } = priority;
        public int Duration { get; } = duration;
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseAttribute(params object?[] parameters) : Attribute
    {
        public object?[] Parameters { get; } = parameters;
    }


    [AttributeUsage(AttributeTargets.Method)]
    public class BeforeAllAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class AfterAllAttribute : Attribute { }


    [AttributeUsage(AttributeTargets.Method)]
    public class BeforeEachAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class AfterEachAttribute : Attribute { }


    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class TestCategoryAttribute(string category) : Attribute
    {
        public string Category { get; } = category;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestCaseSourceAttribute(string sourceMethodName) : Attribute
    {
        public string SourceMethodName { get; } = sourceMethodName;
    }
}
