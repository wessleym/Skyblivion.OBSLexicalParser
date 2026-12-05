using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.Context;
using Skyblivion.OBSLexicalParser.TES5.Types;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class GetActionRefFactory : GetContainerOrGetActionRefFactory
    {
        public GetActionRefFactory()
            : base(TES5LocalVariableParameterMeaning.ACTIVATOR, LastActionRefProperty)
        { }

        public static readonly TES5Property LastActionRefProperty = new TES5Property("LastActionRef", TES5BasicType.T_OBJECTREFERENCE, null, null, null, variable: true);
    }
}