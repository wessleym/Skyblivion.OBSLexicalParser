using System;

namespace Skyblivion.OBSLexicalParser.TES5.Exceptions
{
    class ConversionException : Exception
    {
        public bool Expected { get; }//If true, exception will be logged.  If false, exception will not be caught, and execution will stop.
        public ConversionException(string message, Exception? innerException = null, bool expected = false)
            : base(message, innerException)
        {
            Expected = expected;
        }
    }
}
