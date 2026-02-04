namespace TestLibrary
{
    public static class Assert
    {
        public static void IsTrue(bool condition)
        {
            if (!condition) throw new AssertException("Condition is false");
        }

        public static void AreEqual<T>(T expected, T actual)
        {
            if (!Equals(expected, actual))
                throw new AssertException($"Expected {expected}, but got {actual}");
        }

        public static void IsNull(object? obj)
        {
            if (obj != null)
                throw new AssertException("Object is not null");
        }

        public static void IsInstanceOf<T>(object? value)
        {
            if (value == null || value is not T)
                throw new AssertException($"Object is not instance of {typeof(T).Name}");
        }

        public static void AreArraysEqual<T>(T[] expected, T[] actual) 
        {
            if (ReferenceEquals(expected, actual)) return;
            if (expected == null || actual == null) Throw();

            if (expected!.Length != actual!.Length)
                Throw();

            for (int i = 0; i < expected.Length; i++)
                if (!Equals(expected[i], actual[i]))
                    Throw();

            void Throw()
            {
                string expStr = expected != null && expected.Length <= 10 ? string.Join(", ", expected) : "array";
                string actStr = actual != null && actual.Length <= 10 ? string.Join(", ", actual) : "array";

                throw new AssertException($"Expected [{expStr}], but got [{actStr}]");
            }
        }

        public static T Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new AssertException($"Expected exception of type {typeof(T).Name}, but {ex.GetType().Name} was thrown.");
            }
            throw new AssertException($"Expected exception of type {typeof(T).Name}, but no exception was thrown.");
        }

        public static void StringContains(string expectedSubstring, string actualString)
        {
            if (actualString == null || !actualString.Contains(expectedSubstring))
            {
                throw new AssertException($"Expected string to contain '{expectedSubstring}', but it was: '{actualString ?? "null"}'");
            }
        }

        public static void IsNotEmpty<T>(IEnumerable<T> collection)
        {
            if (collection == null || !collection.Any())
            {
                throw new AssertException("Expected collection to be not empty, but it is.");
            }
        }

        public static void IsInRange(int value, int min, int max)
        {
            if (value < min || value > max)
            {
                throw new AssertException($"Value {value} is out of range [{min}..{max}]");
            }
        }

        public static void All<T>(IEnumerable<T> collection, Func<T, bool> predicate)
        {
            int index = 0;
            foreach (var item in collection)
            {
                if (!predicate(item))
                {
                    throw new AssertException($"Element at index {index} does not match the condition.");
                }
                index++;
            }
        }
    }
}
