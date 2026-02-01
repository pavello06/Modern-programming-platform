using System;
using System.Collections.Generic;
using System.Text;

namespace TestedProject
{
    public interface IPrinter
    {
        void Write(string message);
        void WriteLine(string message);
    }

    public class FilePrinter : IPrinter, IDisposable
    {
        private readonly StreamWriter _writer;

        public FilePrinter(string path)
        {
            _writer = new StreamWriter(path, append: true);
        }

        public void Write(string message)
        {
            _writer.Write(message);
            _writer.Flush();
        }

        public void WriteLine(string message)
        {
            _writer.WriteLine(message);
            _writer.Flush();
        }

        public void Dispose()
        {
            _writer.Dispose();
        }
    }

}
