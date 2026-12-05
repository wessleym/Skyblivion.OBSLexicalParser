using Skyblivion.OBSLexicalParser.TES5.Types;
using System.Globalization;

namespace Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive
{
    class TES5Float : TES5IntegerOrFloat
    {
        public TES5Float(float value)
            : base(value)
        { }

        public override string OutputSingle => FloatValue.ToString(CultureInfo.InvariantCulture);

        public override ITES5Type TES5Type => TES5BasicType.T_FLOAT;

        public override int ConvertedIntValue => (int)FloatValue;
    }
}