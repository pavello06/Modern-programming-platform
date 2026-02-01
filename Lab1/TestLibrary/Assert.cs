namespace TestLibrary
{
    public static class Assert
    {
        public static void IsTrue(bool condition)
        {
            if (!condition) throw new AssertException("Condition is false");
        }

        public static void IsFalse(bool condition)
        {
            if (condition) throw new AssertException("Condition is true");
        }

        public static void AreEqual<T>(T expected, T actual)
        {
            if (!Equals(expected, actual))
                throw new AssertException($"Expected {expected}, but got {actual}");
        }

        public static void AreNotEqual<T>(T notExpected, T actual)
        {
            if (Equals(notExpected, actual))
                throw new AssertException($"Values should not be equal: {actual}");
        }

        public static void IsNull(object obj)
        {
            if (obj != null)
                throw new AssertException("Object is not null");
        }

        public static void IsNotNull(object obj)
        {
            if (obj == null)
                throw new AssertException("Object is null");
        }

        public static void AreEqualLists<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (!object.Equals(expected, actual) &&
                (expected == null || actual == null || !expected.SequenceEqual(actual)))
            {
                var expStr = expected == null ? "null" : $"[{string.Join(", ", expected)}]";
                var actStr = actual == null ? "null" : $"[{string.Join(", ", actual)}]";
                throw new AssertException($"Expected {expStr}, but got {actStr}");
            }
        }

        public static void AreNotEqualLists<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (expected != null && actual != null && expected.SequenceEqual(actual))
            {
                throw new AssertException($"Collections should not be equal: [{string.Join(", ", actual)}]");
            }
        }

        public static void IsInstanceOf<T>(object? value, string? message = null)
        {
            if (value == null || value is not T)
                throw new AssertException($"Object is not instance of {typeof(T).Name}");
        }

        public static void IsNotInstanceOf<T>(object? value, string? message = null)
        {
            if (value is T)
                throw new AssertException($"Object is instance of {typeof(T).Name}");
        }
    }
}
