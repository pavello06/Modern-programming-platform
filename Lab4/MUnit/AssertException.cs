namespace MUnit
{
    public class AssertException(string message) : Exception(message) { }

    public class TimerAssertException : AssertException
    {
        public TimerAssertException(string message) : base(message)
        {
        }
    }
}
