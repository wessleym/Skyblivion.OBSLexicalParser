using Skyblivion.OBSLexicalParser.TES5.Types;
using System.Collections.Generic;

namespace Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive
{
    abstract class TES5IntegerOrFloat : ITES5Primitive
    {
        protected TES5IntegerOrFloat(float floatValue)
        {
            FloatValue = floatValue;
        }
        public float FloatValue { get; }
        public abstract ITES5Type TES5Type { get; }
        public abstract string OutputSingle { get; }
        public IEnumerable<string> Output => [OutputSingle];
        public abstract int ConvertedIntValue { get; }
    }
}
